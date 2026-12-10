using DepiProject.Data;
using DepiProject.Model.Enums;
using MediCare.Data.Booking;
using MediCare.Data.Scheduling;
using MediCare.Services.Booking;
using MediCare.Services.Operations;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Operations;

public sealed class LeaveStore(
    DepiDbContext db,
    IBookingStore bookings,
    IAppointmentStore appointments,
    TimeProvider clock
) : ILeaveStore
{
    private IQueryable<LeaveView> Views(IQueryable<DoctorLeave> query) =>
        query.Select(x => new LeaveView(
            x.Id,
            x.DoctorId,
            x.Doctor.DisplayName,
            x.StartUtc,
            x.EndUtc,
            x.TimeZoneId,
            x.Reason,
            x.State,
            x.Version,
            x.CreatedUtc
        ));

    public Task<List<LeaveView>> List(int? doctor, CancellationToken ct) =>
        Views(
                db.Set<DoctorLeave>()
                    .Where(x => doctor == null || x.DoctorId == doctor)
                    .OrderByDescending(x => x.CreatedUtc)
            )
            .ToListAsync(ct);

    public Task<LeaveView?> Find(Guid id, CancellationToken ct) =>
        Views(db.Set<DoctorLeave>().Where(x => x.Id == id)).SingleOrDefaultAsync(ct);

    public Task<List<LeaveTransition>> History(Guid id, CancellationToken ct) =>
        db.Set<LeaveDecisionEntry>()
            .Where(x => x.LeaveId == id)
            .OrderBy(x => x.Version)
            .Select(x => new LeaveTransition(x.Version, x.Actor, x.State, x.Reason, x.At))
            .ToListAsync(ct);

    public Task<bool> Manager(string actor, CancellationToken ct) =>
        db.Users.AnyAsync(
            u =>
                u.Id == actor
                && u.IsActive
                && db.UserRoles.Any(r =>
                    r.UserId == u.Id
                    && db.Roles.Any(role => role.Id == r.RoleId && role.Name == "Manager")
                ),
            ct
        );

    public void Create(LeaveView x, string actor)
    {
        db.Add(
            new DoctorLeave
            {
                Id = x.Id,
                DoctorId = x.DoctorId,
                StartUtc = x.StartUtc,
                EndUtc = x.EndUtc,
                TimeZoneId = x.TimeZoneId,
                Reason = x.Reason,
                CreatedUtc = x.CreatedUtc,
                State = x.State,
                Version = x.Version,
            }
        );
        db.Add(
            new LeaveDecisionEntry
            {
                LeaveId = x.Id,
                Version = 1,
                Actor = actor,
                State = x.State,
                At = x.CreatedUtc,
                Reason = x.Reason,
            }
        );
    }

    public async Task<List<ImpactRow>> Impact(
        LeaveView leave,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var rows = await (
            from a in db.CapacityBlocking()
            where
                a.DoctorId == leave.DoctorId
                && (a.StartUtc == null || (a.StartUtc < leave.EndUtc && a.EndUtc > leave.StartUtc))
            join record in db.Set<BookingRecord>()
                on a.AppointmentId equals record.AppointmentId
                into records
            from b in records.DefaultIfEmpty()
            orderby a.AppointmentId
            select new
            {
                a.AppointmentId,
                reference = (Guid?)b.Reference,
                patient = a.Patient.FullName,
                a.Status,
                version = (int?)b.Version,
                a.StartUtc,
                a.EndUtc,
                a.StartDateTime,
                a.EndDateTime,
                a.PatientId,
            }
        ).ToListAsync(ct);
        return rows.Select(x => new ImpactRow(
                x.AppointmentId,
                x.reference,
                x.patient,
                x.Status.ToString(),
                x.version,
                x.StartUtc,
                x.EndUtc,
                x.StartDateTime,
                x.EndDateTime,
                x.version == null || x.Status != AppointmentStatus.Confirmed && x.Status != AppointmentStatus.Pending || x.StartUtc == null || x.StartUtc <= now
            ))
            .ToList();
    }

    public async Task CancelAndQueue(
        LeaveView leave,
        List<ImpactRow> rows,
        string actor,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var ids = rows.Select(x => x.AppointmentId).ToArray();
        if (ids.Length == 0)
            return;
        var records = await db.Set<BookingRecord>()
            .Include(x => x.Appointment)
                .ThenInclude(x => x.Patient)
            .Where(x => ids.Contains(x.AppointmentId))
            .ToListAsync(ct);
        foreach (
            var patient in records
                .Select(x => BookingStore.PatientLockKey(x.Appointment.Patient))
                .Distinct()
                .Order(StringComparer.Ordinal)
        )
            await bookings.LockPatient(patient, ct);
        if (records.Any(x => x.Appointment.StartUtc <= clock.GetUtcNow()))
            throw new BookingError(
                409,
                "The appointment start has been reached. Review the impact again."
            );
        foreach (var b in records)
        {
            var before = BookingStore.ReceiptOf(b);
            var after = before with { Status = "Cancelled", Version = before.Version + 1 };
            var request = new ChangeRequest(
                before.Version,
                Guid.NewGuid(),
                "Clinic schedule change"
            );
            await appointments.Apply(
                new(b.AppointmentId, b.TypeId, before),
                after,
                null,
                null,
                actor,
                request,
                "ClinicCancelled",
                leave.Id.ToString("N"),
                now,
                ct
            );
            db.Add(
                new LeaveContact
                {
                    AppointmentId = b.AppointmentId,
                    LeaveId = leave.Id,
                    CreatedUtc = now,
                }
            );
        }
    }

    public async Task Transition(
        LeaveView item,
        string state,
        string actor,
        string reason,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var leave = await db.Set<DoctorLeave>().SingleAsync(x => x.Id == item.Id, ct);
        leave.State = state;
        leave.Version++;
        db.Add(
            new LeaveDecisionEntry
            {
                LeaveId = item.Id,
                Version = leave.Version,
                State = state,
                Actor = actor,
                At = now,
                Reason = reason,
            }
        );
    }
}
