using System.Text.Json.Serialization;
using MediCare.Services.Booking;
using MediCare.Services.Scheduling;

namespace MediCare.Services.Administration;

public sealed record AdminUserItem(
    string UserId,
    string FullName,
    string Email,
    string? PhoneNumber,
    IReadOnlyList<string> Roles,
    bool IsActive,
    DateTime CreatedAt,
    int? DoctorId,
    string? DoctorApprovalStatus,
    int? PatientId
);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record UpdateUserStatusRequest(bool IsActive);

public sealed record DailyCountPoint(string Date, int Count);

public sealed record DailyAmountPoint(string Date, decimal Amount);

public sealed record StatusCountPoint(string Status, int Count);

public sealed record DashboardSummary(
    int TotalPatients,
    int ApprovedDoctors,
    int ActiveReceptionists,
    int TodaysAppointments,
    int CompletedConsultations,
    int CancelledAppointments,
    int NoShows,
    decimal TotalRecordedPayments,
    decimal OutstandingBalances,
    string Currency,
    string TimeZoneId,
    DateOnly FromDate,
    DateOnly UntilDate,
    IReadOnlyList<DailyCountPoint> AppointmentsOverTime,
    IReadOnlyList<StatusCountPoint> StatusDistribution,
    IReadOnlyList<DailyAmountPoint> PaymentsOverTime
);

public sealed record AppointmentReportRow(
    Guid? Reference,
    DateTime LocalStart,
    string PatientName,
    string DoctorName,
    string TypeName,
    string Status,
    decimal? AgreedFee,
    string? Currency
);

public sealed record PaymentReportRow(
    Guid PaymentId,
    Guid AppointmentReference,
    DateTimeOffset RecordedUtc,
    DateTime LocalRecorded,
    string PatientName,
    string DoctorName,
    decimal Amount,
    string Currency,
    string Method,
    string RecordedBy,
    string? Note
);

public sealed record ReportData<T>(
    DateOnly FromDate,
    DateOnly UntilDate,
    string TimeZoneId,
    IReadOnlyList<T> Rows
);

public sealed record ExportedFile(byte[] Content, string ContentType, string FileName);

public interface IAdminAnalyticsStore
{
    Task<DashboardSummary> Dashboard(
        DateOnly from,
        DateOnly until,
        string timeZoneId,
        DateOnly clinicToday,
        CancellationToken ct
    );
    Task<ReportData<AppointmentReportRow>> AppointmentReport(
        DateOnly from,
        DateOnly until,
        string timeZoneId,
        CancellationToken ct
    );
    Task<ReportData<PaymentReportRow>> PaymentReport(
        DateOnly from,
        DateOnly until,
        string timeZoneId,
        CancellationToken ct
    );
}

public sealed class AdminReportService(
    IAdminAnalyticsStore store,
    IScheduleRepository schedules,
    TimeProvider clock
)
{
    private async Task<(DateOnly From, DateOnly Until, string TimeZoneId, DateOnly Today)> Range(
        DateOnly? from,
        DateOnly? until,
        CancellationToken ct
    )
    {
        var policy = await schedules.Policy(ct);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(policy.TimeZoneId);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone).DateTime);
        var end = until ?? today;
        var start = from ?? end.AddDays(-29);
        if (start > end)
            throw new BookingError(400, "Start date cannot be after end date.");
        if (end.DayNumber - start.DayNumber > 366)
            throw new BookingError(400, "Report date range cannot exceed 366 days.");
        return (start, end, policy.TimeZoneId, today);
    }

    public async Task<DashboardSummary> GetDashboard(
        DateOnly? from,
        DateOnly? until,
        CancellationToken ct
    )
    {
        var (start, end, tz, today) = await Range(from, until, ct);
        return await store.Dashboard(start, end, tz, today, ct);
    }

    public async Task<ReportData<AppointmentReportRow>> GetAppointmentReport(
        DateOnly? from,
        DateOnly? until,
        CancellationToken ct
    )
    {
        var (start, end, tz, _) = await Range(from, until, ct);
        return await store.AppointmentReport(start, end, tz, ct);
    }

    public async Task<ReportData<PaymentReportRow>> GetPaymentReport(
        DateOnly? from,
        DateOnly? until,
        CancellationToken ct
    )
    {
        var (start, end, tz, _) = await Range(from, until, ct);
        return await store.PaymentReport(start, end, tz, ct);
    }

    public async Task<ExportedFile> ExportAppointments(
        string format,
        DateOnly? from,
        DateOnly? until,
        CancellationToken ct
    )
    {
        var report = await GetAppointmentReport(from, until, ct);
        string[] headers = ["Reference", "Local Time", "Patient", "Doctor", "Type", "Status", "Agreed Fee"];
        var rows = report.Rows.Select(r => new[]
        {
            r.Reference?.ToString() ?? "Legacy",
            r.LocalStart.ToString("yyyy-MM-dd HH:mm"),
            r.PatientName,
            r.DoctorName,
            r.TypeName,
            r.Status,
            r.AgreedFee is decimal fee ? $"{fee:F2} {r.Currency}" : "N/A",
        });
        return BuildExport(
            format,
            $"appointments-{report.FromDate:yyyyMMdd}-{report.UntilDate:yyyyMMdd}",
            "Appointments Activity Report",
            $"Period: {report.FromDate:yyyy-MM-dd} to {report.UntilDate:yyyy-MM-dd} ({report.TimeZoneId}) | Rows: {report.Rows.Count}",
            headers,
            rows
        );
    }

    public async Task<ExportedFile> ExportPayments(
        string format,
        DateOnly? from,
        DateOnly? until,
        CancellationToken ct
    )
    {
        var report = await GetPaymentReport(from, until, ct);
        var total = report.Rows.Sum(r => r.Amount);
        string[] headers = ["Recorded (Clinic)", "Reference", "Patient", "Doctor", "Method", "Amount (EGP)", "Recorded By", "Note"];
        var rows = report.Rows.Select(r => new[]
        {
            r.LocalRecorded.ToString("yyyy-MM-dd HH:mm"),
            r.AppointmentReference.ToString(),
            r.PatientName,
            r.DoctorName,
            r.Method,
            $"{r.Amount:F2}",
            r.RecordedBy,
            r.Note ?? "",
        });
        return BuildExport(
            format,
            $"payments-{report.FromDate:yyyyMMdd}-{report.UntilDate:yyyyMMdd}",
            "Payments and Revenue Report",
            $"Period: {report.FromDate:yyyy-MM-dd} to {report.UntilDate:yyyy-MM-dd} ({report.TimeZoneId}) | Total: {total:F2} EGP | Rows: {report.Rows.Count}",
            headers,
            rows
        );
    }

    private static ExportedFile BuildExport(
        string format,
        string baseName,
        string title,
        string subtitle,
        string[] headers,
        IEnumerable<string[]> rows
    )
    {
        var fmt = format.Trim().ToLowerInvariant();
        if (fmt == "pdf")
            return new(
                ReportExporter.ToPdf(title, subtitle, headers, rows),
                "application/pdf",
                baseName + ".pdf"
            );
        if (fmt == "xlsx")
            return new(
                ReportExporter.ToXlsx(title, headers, rows),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                baseName + ".xlsx"
            );
        throw new BookingError(400, "Export format must be pdf or xlsx.");
    }
}
