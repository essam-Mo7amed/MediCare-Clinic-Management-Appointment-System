namespace MediCare.Services.Notifications;

public sealed record NotificationView(
    Guid Id,
    string Type,
    string Title,
    string Message,
    Guid? AppointmentReference,
    DateTimeOffset CreatedUtc,
    bool IsRead,
    DateTimeOffset? ReadUtc,
    string EmailStatus,
    string SmsStatus
);

public sealed record NotificationInboxPage(int UnreadCount, IReadOnlyList<NotificationView> Items);

public sealed record NotificationRecipient(
    string UserId,
    string Role,
    string FullName,
    string? Email,
    string? PhoneNumber
);

public sealed record NotificationEventContext(
    string SourceKey,
    string EventType,
    NotificationRecipient Recipient,
    Guid? AppointmentReference,
    DateTime? LocalStart,
    string TimeZoneId,
    string? DoctorName,
    string? PatientName,
    string? LeaveState
);

public sealed record NotificationDraft(
    string SourceKey,
    string RecipientUserId,
    string Type,
    string Title,
    string Message,
    Guid? AppointmentReference,
    string EmailSubject,
    string EmailBody,
    string SmsBody
);

public sealed record PendingBookingEventData(
    string SourceKey,
    int AppointmentId,
    int Version,
    string Kind,
    DateTimeOffset CreatedUtc,
    Guid Reference,
    DateTime LocalStart,
    string TimeZoneId,
    string DoctorName,
    string PatientName,
    NotificationRecipient? PatientRecipient,
    NotificationRecipient? DoctorRecipient
);

public sealed record PendingLeaveDecisionData(
    string SourceKey,
    Guid LeaveId,
    int Version,
    string State,
    DateTimeOffset At,
    DateTime LocalStart,
    string TimeZoneId,
    string DoctorName,
    NotificationRecipient? DoctorRecipient
);

public sealed record DueReminderData(
    string SourceKey,
    int AppointmentId,
    int Version,
    Guid Reference,
    DateTimeOffset StartUtc,
    DateTime LocalStart,
    string TimeZoneId,
    string DoctorName,
    string PatientName,
    NotificationRecipient? PatientRecipient,
    NotificationRecipient? DoctorRecipient
);

public sealed record PendingDeliveryItem(
    Guid NotificationId,
    string RecipientUserId,
    string? Email,
    string? PhoneNumber,
    string Type,
    string Title,
    string Message,
    string EmailStatus,
    string SmsStatus,
    int DeliveryAttempts
);

public sealed record DeliveryOutcome(string Status, string? ErrorDetail = null)
{
    public static DeliveryOutcome Sent() => new("Sent");
    public static DeliveryOutcome Skipped(string reason) => new("Skipped", reason);
    public static DeliveryOutcome Failed(string error) =>
        new("Failed", error.Length <= 300 ? error : error[..300]);
}

public interface IEmailNotificationSender
{
    Task<DeliveryOutcome> SendAsync(
        string toEmail,
        string subject,
        string body,
        CancellationToken ct
    );
}

public interface ISmsNotificationSender
{
    Task<DeliveryOutcome> SendAsync(string toPhone, string message, CancellationToken ct);
}

public interface INotificationRealtimePublisher
{
    Task NotifyUserAsync(string userId, NotificationView notification, CancellationToken ct);
    void RevokeUser(string userId) { }
}

public interface INotificationStore
{
    Task<NotificationInboxPage> Inbox(
        string userId,
        bool unreadOnly,
        int page,
        CancellationToken ct
    );
    Task<(NotificationView? Item, int UnreadCount)> MarkRead(
        string userId,
        Guid id,
        DateTimeOffset now,
        CancellationToken ct
    );
    Task<int> MarkAllRead(string userId, DateTimeOffset now, CancellationToken ct);

    Task<IReadOnlyList<PendingBookingEventData>> PendingBookingEvents(
        DateTimeOffset now,
        CancellationToken ct
    );
    Task<IReadOnlyList<PendingLeaveDecisionData>> PendingLeaveDecisions(
        DateTimeOffset now,
        CancellationToken ct
    );
    Task<IReadOnlyList<DueReminderData>> DueReminders(DateTimeOffset now, CancellationToken ct);
    Task<IReadOnlyList<NotificationView>> PersistNotifications(
        string dispatchKey,
        IReadOnlyList<NotificationDraft> drafts,
        DateTimeOffset now,
        CancellationToken ct
    );
    Task RecordDispatchFailure(string dispatchKey, string error, DateTimeOffset now, CancellationToken ct);
    Task<IReadOnlyList<PendingDeliveryItem>> PendingExternalDeliveries(CancellationToken ct);
    Task UpdateDeliveryOutcome(
        Guid notificationId,
        string emailStatus,
        string smsStatus,
        int attempts,
        string? lastError,
        CancellationToken ct
    );
}

public sealed class NotificationService(INotificationStore store, TimeProvider clock)
{
    public Task<NotificationInboxPage> GetInbox(
        string userId,
        bool unreadOnly,
        int page,
        CancellationToken ct
    )
    {
        if (page is < 1 or > 1000000)
            throw new MediCare.Services.Booking.BookingError(400, "Invalid page.");
        return store.Inbox(userId, unreadOnly, page, ct);
    }

    public async Task<(NotificationView Item, int UnreadCount)> MarkRead(
        string userId,
        Guid id,
        CancellationToken ct
    )
    {
        var (item, unread) = await store.MarkRead(userId, id, clock.GetUtcNow(), ct);
        if (item == null)
            throw new MediCare.Services.Booking.BookingError(404, "Notification not found.");
        return (item, unread);
    }

    public Task<int> MarkAllRead(string userId, CancellationToken ct) =>
        store.MarkAllRead(userId, clock.GetUtcNow(), ct);
}
