using DepiProject.Data;
using DepiProject.Model.Enums;
using MediCare.Data.Booking;
using MediCare.Services.Booking;
using MediCare.Services.Operations;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Operations;

public sealed class DeskVisitStore(DepiDbContext db) : IDeskVisitStore
{
    public Task<bool> Assigned(int doctorId, string actor, CancellationToken cancellationToken) =>
        db.Doctors.AnyAsync(
            doctor =>
                doctor.DoctorId == doctorId
                && doctor.UserId == actor
                && doctor.IsActive
                && doctor.User.IsActive
                && doctor.ApprovalStatus == DoctorApprovalStatus.Approved,
            cancellationToken
        );

    public Task<bool> InConsultation(int doctorId, CancellationToken cancellationToken) =>
        db.Appointments.AnyAsync(
            appointment =>
                appointment.DoctorId == doctorId
                && appointment.Status == AppointmentStatus.InProgress,
            cancellationToken
        );

    public Task<int?> Doctor(Guid reference, CancellationToken cancellationToken) =>
        db.Set<BookingRecord>()
            .Where(record => record.Reference == reference)
            .Select(record => (int?)record.DoctorId)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<Reservation> Reservation(Guid reference, CancellationToken cancellationToken)
    {
        var record = await db.Set<BookingRecord>()
            .AsNoTracking()
            .Include(booking => booking.Appointment)
            .SingleAsync(booking => booking.Reference == reference, cancellationToken);
        return new(
            record.AppointmentId,
            record.TypeId,
            BookingStore.ReceiptOf(record)
        );
    }

    public Task<List<DeskVisit>> Day(
        DateTime localDate,
        string? doctorActor,
        bool waiting,
        CancellationToken cancellationToken
    )
    {
        var until = localDate.AddDays(1);
        var events = db.Set<BookingEvent>();
        var query = db.Set<BookingRecord>()
            .Where(record =>
                record.Appointment.StartDateTime >= localDate
                && record.Appointment.StartDateTime < until
                && (
                    doctorActor == null
                    || record.Appointment.Doctor.UserId == doctorActor
                        && record.Appointment.Doctor.IsActive
                        && record.Appointment.Doctor.ApprovalStatus == DoctorApprovalStatus.Approved
                )
            );
        if (waiting)
            query = query.Where(record =>
                record.Appointment.Status == AppointmentStatus.CheckedIn
            );

        return query
            .OrderBy(record => record.Appointment.StartUtc)
            .ThenBy(record => record.AppointmentId)
            .Select(record => new DeskVisit(
                record.Reference,
                record.DoctorId,
                record.Appointment.Doctor.DisplayName,
                record.Appointment.Patient.FullName,
                record.Appointment.StartUtc!.Value,
                record.Appointment.EndUtc!.Value,
                record.Appointment.Status.ToString(),
                record.Version,
                events
                    .Where(e =>
                        e.AppointmentId == record.AppointmentId && e.Kind == "CheckedIn"
                    )
                    .Select(e => (DateTimeOffset?)e.CreatedUtc)
                    .FirstOrDefault(),
                events
                    .Where(e =>
                        e.AppointmentId == record.AppointmentId && e.Kind == "InProgress"
                    )
                    .Select(e => (DateTimeOffset?)e.CreatedUtc)
                    .FirstOrDefault(),
                events
                    .Where(e =>
                        e.AppointmentId == record.AppointmentId && e.Kind == "Completed"
                    )
                    .Select(e => (DateTimeOffset?)e.CreatedUtc)
                    .FirstOrDefault()
            ))
            .ToListAsync(cancellationToken);
    }
}
