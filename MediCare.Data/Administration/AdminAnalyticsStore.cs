using DepiProject.Data;
using DepiProject.Model.Enums;
using MediCare.Data.Booking;
using MediCare.Data.Finance;
using MediCare.Services.Administration;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Administration;

public sealed class AdminAnalyticsStore(DepiDbContext db) : IAdminAnalyticsStore
{
    private static (DateTimeOffset FromUtc, DateTimeOffset UntilUtc) UtcWindow(
        DateOnly from,
        DateOnly until,
        TimeZoneInfo zone
    )
    {
        var localFrom = from.ToDateTime(TimeOnly.MinValue);
        var localUntil = until.AddDays(1).ToDateTime(TimeOnly.MinValue);
        return (
            new DateTimeOffset(localFrom, zone.GetUtcOffset(localFrom)).ToUniversalTime(),
            new DateTimeOffset(localUntil, zone.GetUtcOffset(localUntil)).ToUniversalTime()
        );
    }

    public async Task<DashboardSummary> Dashboard(
        DateOnly from,
        DateOnly until,
        string timeZoneId,
        DateOnly clinicToday,
        CancellationToken ct
    )
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        var fromDt = from.ToDateTime(TimeOnly.MinValue);
        var untilExcl = until.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var todayStart = clinicToday.ToDateTime(TimeOnly.MinValue);
        var todayEnd = clinicToday.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var (fromUtc, untilUtc) = UtcWindow(from, until, zone);

        var totalPatients = await db.Patients.CountAsync(p => p.IsActive, ct);
        var approvedDoctors = await db.Doctors.CountAsync(
            d => d.IsActive && d.ApprovalStatus == DoctorApprovalStatus.Approved && d.User.IsActive,
            ct
        );
        var activeReceptionists = await (
            from u in db.Users
            join ur in db.UserRoles on u.Id equals ur.UserId
            join r in db.Roles on ur.RoleId equals r.Id
            where u.IsActive && r.Name == "Receptionist"
            select u.Id
        )
            .Distinct()
            .CountAsync(ct);

        var todaysAppointments = await db.Appointments.CountAsync(
            a => a.StartDateTime >= todayStart && a.StartDateTime < todayEnd,
            ct
        );

        var statusCounts = await db.Appointments
            .Where(a => a.StartDateTime >= fromDt && a.StartDateTime < untilExcl)
            .GroupBy(a => a.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        int CountOf(AppointmentStatus s) =>
            statusCounts.FirstOrDefault(x => x.Status == s)?.Count ?? 0;

        var dailyAppointmentsRaw = await db.Appointments
            .Where(a => a.StartDateTime >= fromDt && a.StartDateTime < untilExcl)
            .GroupBy(a => a.StartDateTime.Date)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .OrderBy(x => x.Date)
            .ToListAsync(ct);

        var paymentsInRange = await db.Set<PaymentTransaction>()
            .Where(p => p.RecordedUtc >= fromUtc && p.RecordedUtc < untilUtc)
            .Select(p => new { p.RecordedUtc, p.Amount })
            .ToListAsync(ct);

        var totalRecordedPayments = paymentsInRange.Sum(p => p.Amount);

        var completedChargesSum =
            await db.Set<BookingRecord>()
                .Where(b => b.Appointment.Status == AppointmentStatus.Completed)
                .SumAsync(b => (decimal?)b.Fee, ct) ?? 0m;
        var completedPaidSum =
            await db.Set<PaymentTransaction>()
                .Where(p => p.Booking.Appointment.Status == AppointmentStatus.Completed)
                .SumAsync(p => (decimal?)p.Amount, ct) ?? 0m;
        var outstandingBalances = Math.Max(0m, completedChargesSum - completedPaidSum);

        var appointmentsOverTime = dailyAppointmentsRaw
            .Select(x => new DailyCountPoint(x.Date.ToString("yyyy-MM-dd"), x.Count))
            .ToList();

        var statusDistribution = statusCounts
            .OrderBy(x => x.Status.ToString())
            .Select(x => new StatusCountPoint(x.Status.ToString(), x.Count))
            .ToList();

        var paymentsOverTime = paymentsInRange
            .GroupBy(p => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(p.RecordedUtc, zone).DateTime))
            .OrderBy(g => g.Key)
            .Select(g => new DailyAmountPoint(g.Key.ToString("yyyy-MM-dd"), g.Sum(x => x.Amount)))
            .ToList();

        return new DashboardSummary(
            totalPatients,
            approvedDoctors,
            activeReceptionists,
            todaysAppointments,
            CountOf(AppointmentStatus.Completed),
            CountOf(AppointmentStatus.Cancelled),
            CountOf(AppointmentStatus.NoShow),
            totalRecordedPayments,
            outstandingBalances,
            "EGP",
            timeZoneId,
            from,
            until,
            appointmentsOverTime,
            statusDistribution,
            paymentsOverTime
        );
    }

    public async Task<ReportData<AppointmentReportRow>> AppointmentReport(
        DateOnly from,
        DateOnly until,
        string timeZoneId,
        CancellationToken ct
    )
    {
        var fromDt = from.ToDateTime(TimeOnly.MinValue);
        var untilExcl = until.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var rows = await (
            from a in db.Appointments
            join b in db.Set<BookingRecord>() on a.AppointmentId equals b.AppointmentId into rec
            from booking in rec.DefaultIfEmpty()
            where a.StartDateTime >= fromDt && a.StartDateTime < untilExcl
            orderby a.StartDateTime, a.AppointmentId
            select new AppointmentReportRow(
                booking != null ? (Guid?)booking.Reference : null,
                a.StartDateTime,
                a.Patient.FullName,
                a.Doctor.DisplayName,
                booking != null ? booking.TypeName : "Legacy",
                a.Status.ToString(),
                booking != null ? (decimal?)booking.Fee : null,
                booking != null ? booking.Currency : null
            )
        )
            .Take(2000)
            .ToListAsync(ct);

        return new(from, until, timeZoneId, rows);
    }

    public async Task<ReportData<PaymentReportRow>> PaymentReport(
        DateOnly from,
        DateOnly until,
        string timeZoneId,
        CancellationToken ct
    )
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        var (fromUtc, untilUtc) = UtcWindow(from, until, zone);

        var raw = await (
            from p in db.Set<PaymentTransaction>()
            join u in db.Users on p.ActorId equals u.Id into staff
            from actor in staff.DefaultIfEmpty()
            where p.RecordedUtc >= fromUtc && p.RecordedUtc < untilUtc
            orderby p.RecordedUtc, p.Id
            select new
            {
                p.Id,
                p.Booking.Reference,
                p.RecordedUtc,
                PatientName = p.Booking.Appointment.Patient.FullName,
                DoctorName = p.Booking.Appointment.Doctor.DisplayName,
                p.Amount,
                p.Currency,
                p.Method,
                RecordedBy = actor != null ? actor.FullName : "Staff",
                p.Note,
            }
        )
            .Take(2000)
            .ToListAsync(ct);

        var rows = raw
            .Select(x => new PaymentReportRow(
                x.Id,
                x.Reference,
                x.RecordedUtc,
                TimeZoneInfo.ConvertTime(x.RecordedUtc, zone).DateTime,
                x.PatientName,
                x.DoctorName,
                x.Amount,
                x.Currency,
                x.Method,
                x.RecordedBy,
                x.Note
            ))
            .ToList();

        return new(from, until, timeZoneId, rows);
    }
}
