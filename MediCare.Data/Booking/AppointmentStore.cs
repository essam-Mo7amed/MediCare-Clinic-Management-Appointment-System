using System.Text.Json;
using DepiProject.Data;
using DepiProject.Model.Enums;
using MediCare.Services.Booking;
using MediCare.Services.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Booking;

public sealed class AppointmentChange
{
    public int AppointmentId { get; set; }
    public int Version { get; set; }
    public Guid Key { get; set; }
    public string ActorId { get; set; } = null!;
    public string Operation { get; set; } = null!;
    public string Fingerprint { get; set; } = null!;
    public string BeforeJson { get; set; } = null!;
    public string AfterJson { get; set; } = null!;
    public DateTimeOffset At { get; set; }
    public string? Reason { get; set; }
}

public sealed class AppointmentStore(
    DepiDbContext db,
    TimeProvider clock,
    IScheduleRepository schedules
) : IAppointmentStore
{
    public async Task<Reservation?> Owned(string actor, Guid reference, CancellationToken ct)
    {
        try
        {
            return await ReadOwned(actor, reference, ct);
        }
        catch (Microsoft.Data.SqlClient.SqlException error) when (
            error.Number == 1205 && db.Database.CurrentTransaction is null &&
            System.Transactions.Transaction.Current is null)
        {
            // Only the standalone lookup can be repeated. The unit of work owns transactional failures.
            return await ReadOwned(actor, reference, ct);
        }
    }

    private async Task<Reservation?> ReadOwned(string actor, Guid reference, CancellationToken ct) =>
        await db.Set<BookingRecord>()
            .AsNoTracking()
            .Include(b => b.Appointment)
            .SingleOrDefaultAsync(
                b => b.Reference == reference && b.Appointment.Patient.UserId == actor,
                ct
            )
            is { } b
            ? new(b.AppointmentId, b.TypeId, BookingStore.ReceiptOf(b))
            : null;

    public async Task<SavedBooking?> Replay(string actor, Guid key, CancellationToken ct) =>
        await db.Set<AppointmentChange>()
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.ActorId == actor && x.Key == key, ct)
            is { } h
            ? new(h.Fingerprint, JsonSerializer.Deserialize<Receipt>(h.AfterJson)!)
            : null;

    public async Task<IReadOnlyList<ChangeEntry>> History(
        string actor,
        Guid reference,
        CancellationToken ct
    )
    {
        var b =
            await Owned(actor, reference, ct)
            ?? throw new BookingError(404, "Appointment not found.");
        var entries = await db.Set<AppointmentChange>()
            .AsNoTracking()
            .Where(x => x.AppointmentId == b.Id)
            .OrderBy(x => x.Version)
            .ToListAsync(ct);
        return entries
            .Select(x => new ChangeEntry(
                x.Operation,
                x.At,
                x.Reason,
                JsonSerializer.Deserialize<Receipt>(x.BeforeJson)!,
                JsonSerializer.Deserialize<Receipt>(x.AfterJson)!
            ))
            .ToList();
    }

    public async Task Apply(
        Reservation original,
        Receipt result,
        Slot? slot,
        string? termsVersion,
        string actor,
        ChangeRequest request,
        string operation,
        string fingerprint,
        DateTimeOffset at,
        CancellationToken ct
    )
    {
        var b = await db.Set<BookingRecord>()
            .Include(x => x.Appointment)
            .SingleAsync(x => x.AppointmentId == original.Id, ct);
        if (slot != null)
        {
            b.Appointment.StartUtc = slot.StartUtc;
            b.Appointment.EndUtc = slot.EndUtc;
            b.Appointment.StartDateTime = slot.StartDateTime;
            b.Appointment.EndDateTime = slot.EndDateTime;
            b.TermsVersion = termsVersion!;
            b.TypeName = result.Type;
            b.Fee = result.Fee;
            b.Currency = result.Currency;
            b.DurationMinutes = result.DurationMinutes;
            b.PolicyJson = JsonSerializer.Serialize(result.Policy);
        }
        b.Appointment.Status = Enum.Parse<AppointmentStatus>(result.Status);
        b.Version = result.Version;
        db.Add(
            new AppointmentChange
            {
                AppointmentId = original.Id,
                Version = result.Version,
                Operation = operation,
                ActorId = actor,
                At = at,
                Key = request.IdempotencyKey,
                Fingerprint = fingerprint,
                Reason = request.Reason,
                BeforeJson = JsonSerializer.Serialize(original.Receipt),
                AfterJson = JsonSerializer.Serialize(result),
            }
        );
        db.Add(
            new BookingEvent
            {
                AppointmentId = original.Id,
                Version = result.Version,
                Kind = operation,
                CreatedUtc = at,
                PatientId = result.PatientId,
                DoctorId = result.DoctorId,
            }
        );
    }

    public async Task<AppointmentPage> List(
        string actor,
        AppointmentScope scope,
        AppointmentFilter f,
        CancellationToken ct
    )
    {
        if (
            f.Page is < 1 or > 1000000
            || f.View is not ("upcoming" or "history" or "all")
            || f.From >= f.Until
        )
            throw new BookingError(400, "Invalid appointment filter.");
        var now = clock.GetUtcNow();
        var zone = (await schedules.Policy(ct)).TimeZoneId;
        var tz = TimeZoneInfo.FindSystemTimeZoneById(zone);
        var localNow = TimeZoneInfo.ConvertTime(now, tz).DateTime;
        var rows = db.Appointments.AsNoTracking().AsQueryable();
        if (scope == AppointmentScope.Patient)
            rows = rows.Where(x => x.Patient.UserId == actor);
        if (scope == AppointmentScope.Assigned)
            rows = rows.Where(x => x.Doctor.UserId == actor);
        if (f.DoctorId is int doctor)
            rows = rows.Where(x => x.DoctorId == doctor);
        if (f.Id is int id)
            rows = rows.Where(x => x.AppointmentId == id);
        if (f.Status != null)
        {
            if (
                !Enum.TryParse<AppointmentStatus>(f.Status, true, out var status)
                || !Enum.IsDefined(status)
            )
                throw new BookingError(400, "Invalid status.");
            rows = rows.Where(x => x.Status == status);
        }
        if (f.View != "all")
        {
            bool upcoming = f.View == "upcoming";
            rows = rows.Where(x =>
                (
                    x.Status == AppointmentStatus.CheckedIn || x.Status == AppointmentStatus.InProgress ||
                    (x.Status == AppointmentStatus.Confirmed || x.Status == AppointmentStatus.Pending)
                    && (x.EndUtc != null ? x.EndUtc > now : x.EndDateTime > localNow)
                ) == upcoming
            );
        }
        if (f.From is { } from)
        {
            var local = TimeZoneInfo.ConvertTime(from, tz).DateTime;
            rows = rows.Where(x => x.EndUtc != null ? x.EndUtc > from : x.EndDateTime > local);
        }
        if (f.Until is { } until)
        {
            var local = TimeZoneInfo.ConvertTime(until, tz).DateTime;
            rows = rows.Where(x =>
                x.StartUtc != null ? x.StartUtc < until : x.StartDateTime < local
            );
        }
        var ordered =
            f.View == "history"
                ? rows.OrderByDescending(x => x.StartDateTime).ThenBy(x => x.AppointmentId)
                : rows.OrderBy(x => x.StartDateTime).ThenBy(x => x.AppointmentId);
        var page = await (
            from a in ordered.Skip((f.Page - 1) * 50).Take(51)
            join book in db.Set<BookingRecord>()
                on a.AppointmentId equals book.AppointmentId
                into matches
            from b in matches.DefaultIfEmpty()
            orderby (
                f.View == "history" ? DateTime.MinValue : a.StartDateTime
            ), a.StartDateTime descending, a.AppointmentId
            select new
            {
                a.AppointmentId,
                a.StartUtc,
                a.EndUtc,
                a.StartDateTime,
                a.EndDateTime,
                a.Status,
                doctor = a.Doctor.DisplayName,
                patient = a.Patient.FullName,
                specialty = a.Doctor.Specialization.Name,
                reference = (Guid?)b.Reference,
                b.TypeName,
                fee = (decimal?)b.Fee,
                b.Currency,
                duration = (int?)b.DurationMinutes,
                version = (int?)b.Version,
                b.PolicyJson,
            }
        ).ToListAsync(ct);
        var items = page.Take(50)
            .Select(x =>
            {
                var cutoff =
                    x.PolicyJson == null
                        ? (int?)null
                        : JsonSerializer.Deserialize<ClinicPolicy>(x.PolicyJson)!.CancellationHours;
                var can =
                    scope == AppointmentScope.Patient
                    && cutoff is int hours
                    && x.StartUtc is { } start
                    && AppointmentManagement.CanChange(x.Status.ToString(), start, hours, now);
                return new AppointmentItem(
                    x.AppointmentId,
                    x.reference,
                    x.doctor,
                    x.specialty,
                    x.patient,
                    x.Status.ToString(),
                    x.StartDateTime,
                    x.EndDateTime,
                    x.StartUtc,
                    x.EndUtc,
                    x.TypeName,
                    x.fee,
                    x.Currency,
                    x.duration,
                    x.version,
                    can,
                    cutoff
                );
            })
            .ToList();
        return new(items, page.Count > 50, zone);
    }
}
