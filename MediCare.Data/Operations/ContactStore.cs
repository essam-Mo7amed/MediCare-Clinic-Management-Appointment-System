using DepiProject.Data;
using DepiProject.Model.Enums;
using MediCare.Data.Booking;
using MediCare.Services.Booking;
using MediCare.Services.Operations;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Operations;

public sealed class ContactStore(DepiDbContext db) : IContactStore
{
    public Task<List<ContactItem>> List(bool closed, int page, CancellationToken ct)
    {
        if (page is < 1 or > 1000000)
            throw new BookingError(400, "Invalid page.");

        return (
            from t in db.Set<LeaveContact>()
            join b in db.Set<BookingRecord>()
                on t.ReplacementId equals (int?)b.AppointmentId
                into linked
            from replacement in linked.DefaultIfEmpty()
            where (t.State == "Resolved" || t.State == "Declined") == closed
            orderby t.CreatedUtc, t.AppointmentId
            select new ContactItem(
                t.AppointmentId,
                t.LeaveId,
                t.Original.Reference,
                t.Original.Appointment.Patient.FullName,
                t.Original.Appointment.Patient.PhoneNumber,
                t.Original.Appointment.Patient.Email,
                t.Original.DoctorId,
                t.Original.Appointment.Doctor.DisplayName,
                t.Original.TypeId,
                t.Original.TypeName,
                t.Original.Appointment.StartUtc!.Value,
                t.State,
                t.Version,
                t.CreatedUtc,
                t.ResolvedUtc,
                (Guid?)replacement.Reference
            )
        )
            .Skip((page - 1) * 50)
            .Take(50)
            .ToListAsync(ct);
    }

    public Task<ContactOwner?> Owner(int id, CancellationToken ct) =>
        db.Set<LeaveContact>()
            .Where(x => x.AppointmentId == id)
            .Select(x => new ContactOwner(
                x.Original.DoctorId,
                x.Original.TypeId,
                x.Original.Appointment.PatientId,
                x.Original.Appointment.Patient.UserId
                    ?? "clinic-profile/" + x.Original.Appointment.PatientId,
                x.Original.Appointment.Status == AppointmentStatus.Cancelled,
                x.State,
                x.Version
            ))
            .SingleOrDefaultAsync(ct);

    public Task<List<AttemptView>> Attempts(int id, CancellationToken ct) =>
        db.Set<ContactAttempt>()
            .Where(x => x.AppointmentId == id)
            .OrderBy(x => x.Version)
            .Select(x => new AttemptView(x.Version, x.Actor, x.Channel, x.Outcome, x.Notes, x.At))
            .ToListAsync(ct);

    public Task<bool> Receptionist(string actor, CancellationToken ct) =>
        db.Users.AnyAsync(
            u =>
                u.Id == actor
                && u.IsActive
                && db.UserRoles.Any(r =>
                    r.UserId == actor
                    && db.Roles.Any(role => role.Id == r.RoleId && role.Name == "Receptionist")
                ),
            ct
        );

    private Task<Guid?> Replacement(int id, CancellationToken ct) =>
        (
            from t in db.Set<LeaveContact>()
            join b in db.Set<BookingRecord>() on t.ReplacementId equals (int?)b.AppointmentId
            where t.AppointmentId == id
            select (Guid?)b.Reference
        ).SingleOrDefaultAsync(ct);

    public async Task<ContactResult?> Replay(
        int id,
        Guid key,
        string actor,
        string fingerprint,
        CancellationToken ct
    )
    {
        var a = await db.Set<ContactAttempt>()
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.AppointmentId == id && x.OperationKey == key, ct);
        if (a == null)
            return null;
        if (a.Actor != actor || a.Fingerprint != fingerprint)
            throw new BookingError(409, "Contact operation key was already used.");
        return new(
            a.Version,
            a.Outcome == "Accepted" ? "Resolved" : a.Outcome,
            a.Outcome == "Accepted" ? await Replacement(id, ct) : null
        );
    }

    public Task<List<Guid>> Related(string actor, Guid reference, CancellationToken ct) =>
        (
            from t in db.Set<LeaveContact>()
            join b in db.Set<BookingRecord>() on t.ReplacementId equals (int?)b.AppointmentId
            where
                t.Original.Appointment.Patient.UserId == actor
                && b.Appointment.Patient.UserId == actor
                && (t.Original.Reference == reference || b.Reference == reference)
            select b.Reference == reference ? t.Original.Reference : b.Reference
        ).ToListAsync(ct);

    public async Task<ContactResult> Record(
        int id,
        string actor,
        ContactRequest input,
        string fingerprint,
        Guid? replacement,
        DateTimeOffset at,
        CancellationToken ct
    )
    {
        var task = await db.Set<LeaveContact>().SingleAsync(x => x.AppointmentId == id, ct);
        task.Version++;
        task.State = input.Outcome == "Accepted" ? "Resolved" : input.Outcome;
        if (replacement != null)
            task.ReplacementId = await db.Set<BookingRecord>()
                .Where(x => x.Reference == replacement)
                .Select(x => x.AppointmentId)
                .SingleAsync(ct);
        if (task.State is "Resolved" or "Declined")
            task.ResolvedUtc = at;
        db.Add(
            new ContactAttempt
            {
                AppointmentId = id,
                Version = task.Version,
                OperationKey = input.OperationKey,
                Actor = actor,
                Channel = input.Channel,
                Outcome = input.Outcome,
                Notes = input.Notes,
                Fingerprint = fingerprint,
                At = at,
            }
        );
        return new(task.Version, task.State, replacement);
    }
}
