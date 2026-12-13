using DepiProject.Data;
using DepiProject.Model.Enums;
using MediCare.Data.Booking;
using MediCare.Data.Operations;
using MediCare.Data.Scheduling;
using MediCare.Services.Notifications;
using MediCare.Services.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Notifications;

public sealed class NotificationStore(DepiDbContext db) : INotificationStore
{
    private static readonly string[] SupportedBookingKinds =
    [
        "AppointmentBooked",
        "ReceptionBooked",
        "ReplacementBooked",
        "PatientRescheduled",
        "PatientCancelled",
        "ClinicCancelled",
    ];

    private static NotificationView ToView(NotificationRecord x) =>
        new(
            x.Id,
            x.Type,
            x.Title,
            x.Message,
            x.AppointmentReference,
            x.CreatedUtc,
            x.IsRead,
            x.ReadUtc,
            x.EmailStatus,
            x.SmsStatus
        );

    public async Task<NotificationInboxPage> Inbox(
        string userId,
        bool unreadOnly,
        int page,
        CancellationToken ct
    )
    {
        var baseQuery = db.Set<NotificationRecord>()
            .AsNoTracking()
            .Where(x => x.RecipientUserId == userId);

        var unreadCount = await baseQuery.CountAsync(x => !x.IsRead, ct);
        if (unreadOnly)
            baseQuery = baseQuery.Where(x => !x.IsRead);

        var items = await baseQuery
            .OrderByDescending(x => x.CreatedUtc)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * 50)
            .Take(50)
            .Select(x => new NotificationView(
                x.Id,
                x.Type,
                x.Title,
                x.Message,
                x.AppointmentReference,
                x.CreatedUtc,
                x.IsRead,
                x.ReadUtc,
                x.EmailStatus,
                x.SmsStatus
            ))
            .ToListAsync(ct);

        return new(unreadCount, items);
    }

    public async Task<(NotificationView? Item, int UnreadCount)> MarkRead(
        string userId,
        Guid id,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var item = await db.Set<NotificationRecord>()
            .SingleOrDefaultAsync(x => x.Id == id && x.RecipientUserId == userId, ct);
        if (item == null)
            return (null, 0);

        if (!item.IsRead)
        {
            item.IsRead = true;
            item.ReadUtc = now;
            await db.SaveChangesAsync(ct);
        }

        var unread = await db.Set<NotificationRecord>()
            .CountAsync(x => x.RecipientUserId == userId && !x.IsRead, ct);
        return (ToView(item), unread);
    }

    public async Task<int> MarkAllRead(string userId, DateTimeOffset now, CancellationToken ct)
    {
        await db.Set<NotificationRecord>()
            .Where(x => x.RecipientUserId == userId && !x.IsRead)
            .ExecuteUpdateAsync(
                s => s.SetProperty(x => x.IsRead, true).SetProperty(x => x.ReadUtc, now),
                ct
            );
        return 0;
    }

    public async Task<IReadOnlyList<PendingBookingEventData>> PendingBookingEvents(
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var tz = await db.Set<ClinicPolicy>()
            .AsNoTracking()
            .Select(x => x.TimeZoneId)
            .FirstOrDefaultAsync(ct) ?? "Africa/Cairo";

        var dispatches = db.Set<EventDispatch>();
        var raw = await (
            from e in db.Set<BookingEvent>()
            join b in db.Set<BookingRecord>() on e.AppointmentId equals b.AppointmentId
            where SupportedBookingKinds.Contains(e.Kind)
            orderby e.CreatedUtc, e.AppointmentId, e.Version
            select new
            {
                e.AppointmentId,
                e.Version,
                e.Kind,
                e.CreatedUtc,
                b.Reference,
                b.Appointment.StartDateTime,
                DoctorName = b.Appointment.Doctor.DisplayName,
                DoctorActive = b.Appointment.Doctor.IsActive
                    && b.Appointment.Doctor.ApprovalStatus == DoctorApprovalStatus.Approved,
                DoctorUserId = b.Appointment.Doctor.UserId,
                DoctorUserActive = b.Appointment.Doctor.User.IsActive,
                DoctorEmail = b.Appointment.Doctor.User.Email,
                DoctorPhone = b.Appointment.Doctor.User.PhoneNumber,
                PatientName = b.Appointment.Patient.FullName,
                PatientActive = b.Appointment.Patient.IsActive,
                PatientUserId = b.Appointment.Patient.UserId,
                PatientUserActive = b.Appointment.Patient.User != null && b.Appointment.Patient.User.IsActive,
                PatientEmail = b.Appointment.Patient.User != null ? b.Appointment.Patient.User.Email : null,
                PatientPhone = b.Appointment.Patient.User != null ? b.Appointment.Patient.User.PhoneNumber : null,
            }
        )
            .Take(200)
            .ToListAsync(ct);

        var doneKeys = (
            await dispatches
                .AsNoTracking()
                .Where(d =>
                    d.Status == "Completed"
                    || (d.Status == "Failed" && d.Attempts >= NotificationProcessor.MaxAttempts)
                    || (d.Status == "Pending" && d.NextAttemptUtc > now)
                )
                .Select(d => d.SourceKey)
                .ToListAsync(ct)
        ).ToHashSet(StringComparer.Ordinal);

        var list = new List<PendingBookingEventData>();
        foreach (var x in raw)
        {
            var key = $"booking:{x.AppointmentId}:v{x.Version}:{x.Kind}";
            if (doneKeys.Contains(key))
                continue;

            var pat =
                x.PatientUserId != null && x.PatientActive && x.PatientUserActive
                    ? new NotificationRecipient(
                        x.PatientUserId,
                        "Patient",
                        x.PatientName,
                        x.PatientEmail,
                        x.PatientPhone
                    )
                    : null;
            var doc =
                x.DoctorActive && x.DoctorUserActive
                    ? new NotificationRecipient(
                        x.DoctorUserId,
                        "Doctor",
                        x.DoctorName,
                        x.DoctorEmail,
                        x.DoctorPhone
                    )
                    : null;

            list.Add(
                new PendingBookingEventData(
                    key,
                    x.AppointmentId,
                    x.Version,
                    x.Kind,
                    x.CreatedUtc,
                    x.Reference,
                    x.StartDateTime,
                    tz,
                    x.DoctorName,
                    x.PatientName,
                    pat,
                    doc
                )
            );
        }
        return list;
    }

    public async Task<IReadOnlyList<PendingLeaveDecisionData>> PendingLeaveDecisions(
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var dispatches = db.Set<EventDispatch>();
        var raw = await (
            from d in db.Set<LeaveDecisionEntry>()
            join l in db.Set<DoctorLeave>() on d.LeaveId equals l.Id
            where d.State == "Approved" || d.State == "Rejected" || d.State == "Withdrawn"
            orderby d.At, d.LeaveId, d.Version
            select new
            {
                d.LeaveId,
                d.Version,
                d.State,
                d.At,
                l.StartUtc,
                l.TimeZoneId,
                DoctorName = l.Doctor.DisplayName,
                DoctorActive = l.Doctor.IsActive,
                DoctorUserId = l.Doctor.UserId,
                DoctorUserActive = l.Doctor.User.IsActive,
                DoctorEmail = l.Doctor.User.Email,
                DoctorPhone = l.Doctor.User.PhoneNumber,
            }
        )
            .Take(200)
            .ToListAsync(ct);

        var doneKeys = (
            await dispatches
                .AsNoTracking()
                .Where(d =>
                    d.Status == "Completed"
                    || (d.Status == "Failed" && d.Attempts >= NotificationProcessor.MaxAttempts)
                    || (d.Status == "Pending" && d.NextAttemptUtc > now)
                )
                .Select(d => d.SourceKey)
                .ToListAsync(ct)
        ).ToHashSet(StringComparer.Ordinal);

        var list = new List<PendingLeaveDecisionData>();
        foreach (var x in raw)
        {
            var key = $"leave:{x.LeaveId:N}:v{x.Version}:{x.State}";
            if (doneKeys.Contains(key))
                continue;

            var zone = TimeZoneInfo.FindSystemTimeZoneById(x.TimeZoneId);
            var localStart = TimeZoneInfo.ConvertTime(x.StartUtc, zone).DateTime;
            var doc =
                x.DoctorActive && x.DoctorUserActive
                    ? new NotificationRecipient(
                        x.DoctorUserId,
                        "Doctor",
                        x.DoctorName,
                        x.DoctorEmail,
                        x.DoctorPhone
                    )
                    : null;

            list.Add(
                new PendingLeaveDecisionData(
                    key,
                    x.LeaveId,
                    x.Version,
                    x.State,
                    x.At,
                    localStart,
                    x.TimeZoneId,
                    x.DoctorName,
                    doc
                )
            );
        }
        return list;
    }

    public async Task<IReadOnlyList<DueReminderData>> DueReminders(
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var tz = await db.Set<ClinicPolicy>()
            .AsNoTracking()
            .Select(x => x.TimeZoneId)
            .FirstOrDefaultAsync(ct) ?? "Africa/Cairo";
        var horizon = now.AddHours(24);

        var raw = await (
            from b in db.Set<BookingRecord>()
            where
                (b.Appointment.Status == AppointmentStatus.Confirmed
                 || b.Appointment.Status == AppointmentStatus.Pending)
                && b.Appointment.StartUtc != null
                && b.Appointment.StartUtc > now
                && b.Appointment.StartUtc <= horizon
            orderby b.Appointment.StartUtc
            select new
            {
                b.AppointmentId,
                b.Version,
                b.Reference,
                StartUtc = b.Appointment.StartUtc!.Value,
                b.Appointment.StartDateTime,
                DoctorName = b.Appointment.Doctor.DisplayName,
                DoctorActive = b.Appointment.Doctor.IsActive
                    && b.Appointment.Doctor.ApprovalStatus == DoctorApprovalStatus.Approved,
                DoctorUserId = b.Appointment.Doctor.UserId,
                DoctorUserActive = b.Appointment.Doctor.User.IsActive,
                DoctorEmail = b.Appointment.Doctor.User.Email,
                DoctorPhone = b.Appointment.Doctor.User.PhoneNumber,
                PatientName = b.Appointment.Patient.FullName,
                PatientActive = b.Appointment.Patient.IsActive,
                PatientUserId = b.Appointment.Patient.UserId,
                PatientUserActive = b.Appointment.Patient.User != null && b.Appointment.Patient.User.IsActive,
                PatientEmail = b.Appointment.Patient.User != null ? b.Appointment.Patient.User.Email : null,
                PatientPhone = b.Appointment.Patient.User != null ? b.Appointment.Patient.User.PhoneNumber : null,
            }
        )
            .Take(200)
            .ToListAsync(ct);

        var doneKeys = (
            await db.Set<EventDispatch>()
                .AsNoTracking()
                .Where(d =>
                    d.SourceKey.StartsWith("reminder:")
                    && (
                        d.Status == "Completed"
                        || (d.Status == "Failed" && d.Attempts >= NotificationProcessor.MaxAttempts)
                        || (d.Status == "Pending" && d.NextAttemptUtc > now)
                    )
                )
                .Select(d => d.SourceKey)
                .ToListAsync(ct)
        ).ToHashSet(StringComparer.Ordinal);

        var list = new List<DueReminderData>();
        foreach (var x in raw)
        {
            var key = $"reminder:{x.AppointmentId}:v{x.Version}";
            if (doneKeys.Contains(key))
                continue;

            var pat =
                x.PatientUserId != null && x.PatientActive && x.PatientUserActive
                    ? new NotificationRecipient(
                        x.PatientUserId,
                        "Patient",
                        x.PatientName,
                        x.PatientEmail,
                        x.PatientPhone
                    )
                    : null;
            var doc =
                x.DoctorActive && x.DoctorUserActive
                    ? new NotificationRecipient(
                        x.DoctorUserId,
                        "Doctor",
                        x.DoctorName,
                        x.DoctorEmail,
                        x.DoctorPhone
                    )
                    : null;

            list.Add(
                new DueReminderData(
                    key,
                    x.AppointmentId,
                    x.Version,
                    x.Reference,
                    x.StartUtc,
                    x.StartDateTime,
                    tz,
                    x.DoctorName,
                    x.PatientName,
                    pat,
                    doc
                )
            );
        }
        return list;
    }

    public async Task<IReadOnlyList<NotificationView>> PersistNotifications(
        string dispatchKey,
        IReadOnlyList<NotificationDraft> drafts,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var dispatch = await db.Set<EventDispatch>().FindAsync([dispatchKey], ct);
            if (dispatch == null)
            {
                dispatch = new EventDispatch
                {
                    SourceKey = dispatchKey,
                    Status = "Completed",
                    Attempts = 1,
                    NextAttemptUtc = now,
                    ProcessedUtc = now,
                };
                db.Add(dispatch);
            }
            else
            {
                if (dispatch.Status == "Completed")
                {
                    await tx.RollbackAsync(ct);
                    return [];
                }
                dispatch.Status = "Completed";
                dispatch.Attempts++;
                dispatch.ProcessedUtc = now;
                dispatch.LastError = null;
            }

            var created = new List<NotificationRecord>();
            foreach (var d in drafts)
            {
                var exists = await db.Set<NotificationRecord>()
                    .AnyAsync(
                        n => n.RecipientUserId == d.RecipientUserId && n.SourceKey == d.SourceKey,
                        ct
                    );
                if (exists)
                    continue;

                var entity = new NotificationRecord
                {
                    Id = Guid.NewGuid(),
                    RecipientUserId = d.RecipientUserId,
                    SourceKey = d.SourceKey,
                    Type = d.Type,
                    Title = d.Title,
                    Message = d.Message,
                    AppointmentReference = d.AppointmentReference,
                    CreatedUtc = now,
                    IsRead = false,
                    EmailStatus = "Pending",
                    SmsStatus = "Pending",
                    DeliveryAttempts = 0,
                };
                db.Add(entity);
                created.Add(entity);
            }

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return created.Select(ToView).ToList();
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task RecordDispatchFailure(
        string dispatchKey,
        string error,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var truncated = error.Length <= 300 ? error : error[..300];
        var dispatch = await db.Set<EventDispatch>().FindAsync([dispatchKey], ct);
        if (dispatch == null)
        {
            db.Add(
                new EventDispatch
                {
                    SourceKey = dispatchKey,
                    Status = "Pending",
                    Attempts = 1,
                    NextAttemptUtc = now.AddSeconds(30),
                    LastError = truncated,
                }
            );
        }
        else
        {
            dispatch.Attempts++;
            dispatch.Status =
                dispatch.Attempts >= NotificationProcessor.MaxAttempts ? "Failed" : "Pending";
            dispatch.NextAttemptUtc = now.AddSeconds(30 * dispatch.Attempts);
            dispatch.LastError = truncated;
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<PendingDeliveryItem>> PendingExternalDeliveries(
        CancellationToken ct
    ) =>
        await (
            from n in db.Set<NotificationRecord>()
            join u in db.Users on n.RecipientUserId equals u.Id
            where
                u.IsActive
                && n.DeliveryAttempts < NotificationProcessor.MaxAttempts
                && (
                    n.EmailStatus == "Pending"
                    || n.EmailStatus == "Failed"
                    || n.SmsStatus == "Pending"
                    || n.SmsStatus == "Failed"
                )
            orderby n.CreatedUtc
            select new PendingDeliveryItem(
                n.Id,
                n.RecipientUserId,
                u.Email,
                u.PhoneNumber,
                n.Type,
                n.Title,
                n.Message,
                n.EmailStatus,
                n.SmsStatus,
                n.DeliveryAttempts
            )
        )
            .Take(100)
            .ToListAsync(ct);

    public async Task UpdateDeliveryOutcome(
        Guid notificationId,
        string emailStatus,
        string smsStatus,
        int attempts,
        string? lastError,
        CancellationToken ct
    )
    {
        var entity = await db.Set<NotificationRecord>().FindAsync([notificationId], ct);
        if (entity == null)
            return;
        entity.EmailStatus = emailStatus;
        entity.SmsStatus = smsStatus;
        entity.DeliveryAttempts = attempts;
        entity.LastError = lastError?.Length > 300 ? lastError[..300] : lastError;
        await db.SaveChangesAsync(ct);
    }
}
