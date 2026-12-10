using DepiProject.Data;
using DepiProject.Model;
using DepiProject.Model.Enums;

namespace MediCare.Data.Scheduling;

public static class ScheduleQueries
{
    public static IQueryable<Doctor> PublicDoctors(this DepiDbContext db) =>
        db.Doctors.Where(d => d.ApprovalStatus == DoctorApprovalStatus.Approved && d.IsActive &&
            d.User.IsActive && d.Specialization.IsActive);

    internal static IQueryable<Appointment> CapacityBlocking(this DepiDbContext db) =>
        db.Appointments.Where(a => a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed ||
            a.Status == AppointmentStatus.CheckedIn || a.Status == AppointmentStatus.InProgress);
}
