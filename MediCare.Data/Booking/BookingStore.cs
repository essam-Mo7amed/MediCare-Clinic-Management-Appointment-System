using System.Text.Json;
using DepiProject.Data;
using DepiProject.Model;
using DepiProject.Model.Enums;
using MediCare.Data.Scheduling;
using MediCare.Services.Booking;
using MediCare.Services.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Booking;

internal static class CapacityLock
{
    internal static Task Acquire(DepiDbContext db, string resource, CancellationToken ct) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            DECLARE @result int;
            EXEC @result=sys.sp_getapplock @Resource={resource}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=8000;
            IF @result<0 THROW 51001, 'Capacity lock unavailable', 1;
            """,
            ct
        );
}

public sealed class BookingStore(DepiDbContext db) : IBookingStore
{
    internal static string PatientLockKey(Patient p) => p.UserId ?? $"clinic-profile/{p.PatientId}";

    public async Task<string?> PatientKey(int id, CancellationToken ct)
    {
        var p = await db.Patients.AsNoTracking().SingleOrDefaultAsync(x => x.PatientId == id && x.IsActive, ct);
        return p != null && (p.UserId == null || await ActivePatient(p.UserId, ct) == id) ? PatientLockKey(p) : null;
    }

    public Task LockPatient(string userId, CancellationToken ct) =>
        CapacityLock.Acquire(db, "booking/patient/" + userId, ct);

    public Task<int?> ActivePatient(string userId, CancellationToken ct) =>
        db
            .Patients.Where(x =>
                x.UserId == userId
                && x.IsActive
                && x.User!.IsActive
                && db.UserRoles.Any(r =>
                    r.UserId == userId
                    && db.Roles.Any(role => role.Id == r.RoleId && role.Name == "Patient")
                )
            )
            .Select(x => (int?)x.PatientId)
            .SingleOrDefaultAsync(ct);

    private IQueryable<BookingRecord> Owned(string actor) =>
        db.Set<BookingRecord>()
            .AsNoTracking()
            .Include(x => x.Appointment)
            .Where(x => x.ActorId == actor);

    internal static Receipt ReceiptOf(BookingRecord x) =>
        new(
            x.Reference,
            x.DoctorId,
            x.Appointment.PatientId,
            x.TypeName,
            x.Appointment.StartUtc!.Value,
            x.Appointment.EndUtc!.Value,
            x.DurationMinutes,
            x.Fee,
            x.Currency,
            JsonSerializer.Deserialize<ClinicPolicy>(x.PolicyJson)!,
            x.Appointment.Status.ToString(),
            x.Version
        );

    public async Task<SavedBooking?> Previous(string actor, Guid key, CancellationToken ct)
    {
        var b = await Owned(actor).SingleOrDefaultAsync(x => x.IdempotencyKey == key, ct);
        if (b == null)
            return null;
        var original =
            b.Version == 1
                ? ReceiptOf(b)
                : JsonSerializer.Deserialize<Receipt>(
                    await db.Set<AppointmentChange>()
                        .Where(x => x.AppointmentId == b.AppointmentId && x.Version == 2)
                        .Select(x => x.BeforeJson)
                        .SingleAsync(ct)
                )!;
        return new(b.Fingerprint, original);
    }

    public async Task<Receipt?> ByReference(string actor, Guid reference, CancellationToken ct) =>
        await db.Set<BookingRecord>().AsNoTracking().Include(b => b.Appointment)
            .Where(b => b.Appointment.Patient.UserId == actor).SingleOrDefaultAsync(
                x => x.Reference == reference && x.Appointment.Patient.IsActive,
                ct
            )
            is { } b
            ? ReceiptOf(b)
            : null;

    public Task<bool> Overlaps(
        int patientId,
        Slot slot,
        CancellationToken ct,
        int? excludeAppointmentId = null
    ) =>
        db.CapacityBlocking()
            .AnyAsync(
                x =>
                    x.PatientId == patientId
                    && x.AppointmentId != excludeAppointmentId
                    && (x.StartUtc == null || x.StartUtc < slot.EndUtc && x.EndUtc > slot.StartUtc),
                ct
            );

    public void Add(BookingDraft d, string eventKind = "AppointmentBooked")
    {
        var r = d.Receipt;
        var appointment = new Appointment
        {
            DoctorId = r.DoctorId,
            PatientId = r.PatientId,
            StartUtc = r.StartUtc,
            EndUtc = r.EndUtc,
            StartDateTime = d.Slot.StartDateTime,
            EndDateTime = d.Slot.EndDateTime,
            CreatedAt = d.CreatedUtc.UtcDateTime,
            Notes = d.Notes,
            Status = Enum.Parse<AppointmentStatus>(r.Status),
        };
        var booking = new BookingRecord
        {
            Appointment = appointment,
            RecommendationRecordId = d.RecommendationRecordId,
            Reference = r.Reference,
            DoctorId = r.DoctorId,
            TypeId = d.Term.TypeId,
            ActorId = d.UserId,
            IdempotencyKey = d.Key,
            Fingerprint = d.Fingerprint,
            TermsVersion = d.TermsVersion,
            TypeName = r.Type,
            Fee = r.Fee,
            Currency = r.Currency,
            DurationMinutes = r.DurationMinutes,
            PolicyJson = JsonSerializer.Serialize(r.Policy),
            Version = r.Version,
        };
        db.Add(
            new BookingEvent
            {
                Booking = booking,
                Version = r.Version,
                Kind = eventKind,
                CreatedUtc = d.CreatedUtc,
                DoctorId = r.DoctorId,
                PatientId = r.PatientId,
            }
        );
    }
}
