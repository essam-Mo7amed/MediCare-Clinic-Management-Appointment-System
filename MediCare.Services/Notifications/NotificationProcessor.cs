namespace MediCare.Services.Notifications;

public sealed class NotificationProcessor(
    INotificationStore store,
    IEmailNotificationSender emailSender,
    ISmsNotificationSender smsSender,
    INotificationRealtimePublisher realtime,
    TimeProvider clock
)
{
    public const int MaxAttempts = 3;

    public async Task<int> ProcessPendingAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var created = new List<(NotificationView View, string RecipientUserId)>();

        foreach (var ev in await store.PendingBookingEvents(now, ct))
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var drafts = new List<NotificationDraft>();
                if (ev.PatientRecipient != null)
                    drafts.Add(
                        NotificationFactory.Create(
                            new(
                                ev.SourceKey,
                                ev.Kind,
                                ev.PatientRecipient,
                                ev.Reference,
                                ev.LocalStart,
                                ev.TimeZoneId,
                                ev.DoctorName,
                                ev.PatientName,
                                null
                            )
                        )
                    );
                if (ev.DoctorRecipient != null)
                    drafts.Add(
                        NotificationFactory.Create(
                            new(
                                ev.SourceKey,
                                ev.Kind,
                                ev.DoctorRecipient,
                                ev.Reference,
                                ev.LocalStart,
                                ev.TimeZoneId,
                                ev.DoctorName,
                                ev.PatientName,
                                null
                            )
                        )
                    );

                var persisted = await store.PersistNotifications(ev.SourceKey, drafts, now, ct);
                foreach (var view in persisted)
                {
                    var recipientId =
                        drafts.FirstOrDefault(d => d.Title == view.Title && d.Message == view.Message)?.RecipientUserId
                        ?? ev.PatientRecipient?.UserId
                        ?? ev.DoctorRecipient?.UserId;
                    if (recipientId != null)
                        created.Add((view, recipientId));
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                await store.RecordDispatchFailure(ev.SourceKey, ex.Message, now, ct);
            }
        }

        foreach (var lv in await store.PendingLeaveDecisions(now, ct))
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var drafts = new List<NotificationDraft>();
                if (lv.DoctorRecipient != null)
                {
                    var eventType = "Leave" + lv.State;
                    drafts.Add(
                        NotificationFactory.Create(
                            new(
                                lv.SourceKey,
                                eventType,
                                lv.DoctorRecipient,
                                null,
                                lv.LocalStart,
                                lv.TimeZoneId,
                                lv.DoctorName,
                                null,
                                lv.State
                            )
                        )
                    );
                }

                var persisted = await store.PersistNotifications(lv.SourceKey, drafts, now, ct);
                if (lv.DoctorRecipient != null)
                    foreach (var view in persisted)
                        created.Add((view, lv.DoctorRecipient.UserId));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                await store.RecordDispatchFailure(lv.SourceKey, ex.Message, now, ct);
            }
        }

        foreach (var rem in await store.DueReminders(now, ct))
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var drafts = new List<NotificationDraft>();
                if (rem.PatientRecipient != null)
                    drafts.Add(
                        NotificationFactory.Create(
                            new(
                                rem.SourceKey,
                                "AppointmentReminder",
                                rem.PatientRecipient,
                                rem.Reference,
                                rem.LocalStart,
                                rem.TimeZoneId,
                                rem.DoctorName,
                                rem.PatientName,
                                null
                            )
                        )
                    );
                if (rem.DoctorRecipient != null)
                    drafts.Add(
                        NotificationFactory.Create(
                            new(
                                rem.SourceKey,
                                "AppointmentReminder",
                                rem.DoctorRecipient,
                                rem.Reference,
                                rem.LocalStart,
                                rem.TimeZoneId,
                                rem.DoctorName,
                                rem.PatientName,
                                null
                            )
                        )
                    );

                var persisted = await store.PersistNotifications(rem.SourceKey, drafts, now, ct);
                foreach (var view in persisted)
                {
                    var recipientId =
                        drafts.FirstOrDefault(d => d.Title == view.Title && d.Message == view.Message)?.RecipientUserId
                        ?? rem.PatientRecipient?.UserId
                        ?? rem.DoctorRecipient?.UserId;
                    if (recipientId != null)
                        created.Add((view, recipientId));
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                await store.RecordDispatchFailure(rem.SourceKey, ex.Message, now, ct);
            }
        }

        foreach (var (view, recipientUserId) in created)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                await realtime.NotifyUserAsync(recipientUserId, view, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // SignalR push failure must never break durable delivery.
            }
        }

        foreach (var item in await store.PendingExternalDeliveries(ct))
        {
            ct.ThrowIfCancellationRequested();
            var emailStatus = item.EmailStatus;
            var smsStatus = item.SmsStatus;
            string? lastError = null;

            if (emailStatus is "Pending" or "Failed")
            {
                if (string.IsNullOrWhiteSpace(item.Email))
                {
                    emailStatus = "Skipped";
                }
                else
                {
                    try
                    {
                        var outcome = await emailSender.SendAsync(
                            item.Email,
                            $"MediCare: {item.Title}",
                            item.Message,
                            ct
                        );
                        emailStatus = outcome.Status;
                        if (outcome.Status == "Failed")
                            lastError = outcome.ErrorDetail;
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        emailStatus = "Failed";
                        lastError = ex.Message;
                    }
                }
            }

            if (smsStatus is "Pending" or "Failed")
            {
                if (string.IsNullOrWhiteSpace(item.PhoneNumber))
                {
                    smsStatus = "Skipped";
                }
                else
                {
                    try
                    {
                        var outcome = await smsSender.SendAsync(
                            item.PhoneNumber,
                            $"MediCare: {item.Message}",
                            ct
                        );
                        smsStatus = outcome.Status;
                        if (outcome.Status == "Failed")
                            lastError ??= outcome.ErrorDetail;
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        smsStatus = "Failed";
                        lastError ??= ex.Message;
                    }
                }
            }

            await store.UpdateDeliveryOutcome(
                item.NotificationId,
                emailStatus,
                smsStatus,
                item.DeliveryAttempts + 1,
                lastError,
                ct
            );
        }

        return created.Count;
    }
}
