using DepiProject.Data;
using DepiProject.Model.Enums;
using MediCare.Data.Booking;
using MediCare.Services.Booking;
using MediCare.Services.Clinical;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Clinical;

public sealed class FollowUpEligibility(DepiDbContext db) : IFollowUpEligibility
{
    public Task<bool> CoversReservation(int appointmentId, DateTimeOffset start, CancellationToken ct) =>
        db.Set<BookingRecord>().AnyAsync(b => b.AppointmentId == appointmentId &&
            db.Set<MedicalRecord>().Any(r => r.Id == b.RecommendationRecordId &&
                EF.Property<DateTimeOffset?>(r, "FollowUpUntil") >= start && r.ReleasedUtc <= start), ct);

    // The booking transaction holds the patient and doctor capacity locks through insertion.
    public Task<int?> AvailableRecommendation(int patientId, int doctorId, DateTimeOffset start, CancellationToken ct) =>
        db.Set<MedicalRecord>().Where(r => r.PatientId == patientId && r.DoctorId == doctorId &&
            r.Status == "Released" && EF.Property<DateTimeOffset?>(r, "FollowUpUntil") >= start && r.ReleasedUtc <= start &&
            !db.Set<BookingRecord>().Any(b => b.RecommendationRecordId == r.Id &&
                b.Appointment.Status != AppointmentStatus.Cancelled))
            .OrderBy(r => EF.Property<DateTimeOffset?>(r, "FollowUpUntil")).ThenBy(r => r.Id).Select(r => (int?)r.Id).FirstOrDefaultAsync(ct);
}
