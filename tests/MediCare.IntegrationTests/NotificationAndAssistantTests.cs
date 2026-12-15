using System.Net;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using DepiProject.Services;
using MediCare.Data.Booking;
using MediCare.Data.Notifications;
using MediCare.Services.Assistant;
using MediCare.Services.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace MediCare.IntegrationTests;

public sealed class NotificationAndAssistantTests(ClinicFixture fixture)
    : BookingTestBase(fixture),
        IClassFixture<ClinicFixture>
{
    private sealed class FakeEmailSender(bool failFirst) : IEmailNotificationSender
    {
        private int calls;
        public List<(string To, string Subject, string Body)> Sent { get; } = [];

        public Task<DeliveryOutcome> SendAsync(string toEmail, string subject, string body, CancellationToken ct)
        {
            calls++;
            if (failFirst && calls == 1)
                return Task.FromResult(DeliveryOutcome.Failed("Simulated transient email error"));
            Sent.Add((toEmail, subject, body));
            return Task.FromResult(DeliveryOutcome.Sent());
        }
    }

    private sealed class FakeSmsSender : ISmsNotificationSender
    {
        public List<(string To, string Message)> Sent { get; } = [];
        public Task<DeliveryOutcome> SendAsync(string toPhone, string message, CancellationToken ct)
        {
            Sent.Add((toPhone, message));
            return Task.FromResult(DeliveryOutcome.Sent());
        }
    }

    private sealed class RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<(Uri Uri, string AuthScheme, string Body)> Requests { get; } = [];
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content == null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add((request.RequestUri!, request.Headers.Authorization?.Scheme ?? "", body));
            return respond(request);
        }
    }

    [Fact]
    public async Task NotificationsPersistDeduplicateRetryIsolateAndRespectClinicOnlyPatients()
    {
        using var patient = await Patient();
        using var stranger = await Patient();
        using var desk = await Desk();
        using var doctor = clinic.OpenClient();

        var slot = await Offering(patient);
        await AuthorizeLeaveDoctor(doctor, slot.DoctorId);

        // Online patient books, plus clinic-only patient without account books.
        var onlineBooking = await Read(await patient.PostAsJsonAsync(Route, slot));
        var clinicPatientRes = await desk.PostAsJsonAsync(
            Profiles,
            new MediCare.Services.Operations.RegisterProfile("Offline Clinic Patient", "01122334455", null)
        );
        clinicPatientRes.EnsureSuccessStatusCode();
        var clinicPatient = await clinicPatientRes.Content.ReadFromJsonAsync<JsonElement>();
        var offlineBooking = await Read(
            await desk.PostAsJsonAsync(
                $"{Profiles}/{clinicPatient.GetProperty("id").GetInt32()}/bookings",
                slot with { StartUtc = slot.StartUtc.AddMinutes(30), IdempotencyKey = Guid.NewGuid() }
            )
        );

        var fakeEmail = new FakeEmailSender(failFirst: true);
        var fakeSms = new FakeSmsSender();
        using (var scope = clinic.OpenScope())
        {
            var proc = new NotificationProcessor(
                scope.ServiceProvider.GetRequiredService<INotificationStore>(),
                fakeEmail,
                fakeSms,
                scope.ServiceProvider.GetRequiredService<INotificationRealtimePublisher>(),
                clinic.Clock
            );

            // First pass creates notifications, fails 1st email delivery, leaves booking Confirmed.
            var created = await proc.ProcessPendingAsync(default);
            Assert.True(created >= 3); // Patient+Doctor for onlineBooking, Doctor only for offlineBooking

            // Second pass creates ZERO duplicate notifications and completes retry delivery.
            var secondCreated = await proc.ProcessPendingAsync(default);
            Assert.Equal(0, secondCreated);
        }

        // Booking remains intact despite first delivery failure.
        await using (var db = clinic.OpenContext())
        {
            var rec = await db.Set<BookingRecord>().Include(b => b.Appointment)
                .SingleAsync(b => b.Reference == onlineBooking.Reference);
            Assert.Equal("Confirmed", rec.Appointment.Status.ToString());

            var notifs = await db.Set<NotificationRecord>()
                .Where(n => n.AppointmentReference == onlineBooking.Reference)
                .ToListAsync();
            Assert.Equal(2, notifs.Count);
            Assert.All(notifs, n => Assert.Equal("Sent", n.EmailStatus));

            // Clinic-only patient produced only the Doctor notification, never a fabricated user notification.
            var offlineNotifs = await db.Set<NotificationRecord>()
                .Where(n => n.AppointmentReference == offlineBooking.Reference)
                .ToListAsync();
            Assert.Single(offlineNotifs);
        }

        // Patient inbox shows own notification and supports mark-read; stranger is isolated (404 / empty).
        var patInbox = await patient.GetFromJsonAsync<NotificationInboxPage>("/api/notifications");
        Assert.NotNull(patInbox);
        Assert.Contains(patInbox!.Items, x => x.AppointmentReference == onlineBooking.Reference && !x.IsRead);
        var targetId = patInbox.Items.First(x => x.AppointmentReference == onlineBooking.Reference).Id;

        var strangerInbox = await stranger.GetFromJsonAsync<NotificationInboxPage>("/api/notifications");
        Assert.DoesNotContain(strangerInbox!.Items, x => x.AppointmentReference == onlineBooking.Reference);
        using var forbiddenRead = await stranger.PostAsync($"/api/notifications/{targetId}/read", null);
        Assert.Equal(HttpStatusCode.NotFound, forbiddenRead.StatusCode);

        using var markReadRes = await patient.PostAsync($"/api/notifications/{targetId}/read", null);
        markReadRes.EnsureSuccessStatusCode();
        var afterRead = await patient.GetFromJsonAsync<NotificationInboxPage>("/api/notifications?unreadOnly=true");
        Assert.DoesNotContain(afterRead!.Items, x => x.Id == targetId);

        // Reschedule & Cancel emit subsequent notifications cleanly without leaking private notes.
        (await patient.PostAsJsonAsync(Changes(onlineBooking, "reschedule"), Move(onlineBooking, slot, 60))).EnsureSuccessStatusCode();
        (await patient.PostAsJsonAsync(Changes(onlineBooking, "cancel"), new { expectedVersion = 2, idempotencyKey = Guid.NewGuid(), reason = "Private reason check" })).EnsureSuccessStatusCode();

        using (var scope = clinic.OpenScope())
        {
            var proc = new NotificationProcessor(
                scope.ServiceProvider.GetRequiredService<INotificationStore>(),
                fakeEmail,
                fakeSms,
                scope.ServiceProvider.GetRequiredService<INotificationRealtimePublisher>(),
                clinic.Clock
            );
            await proc.ProcessPendingAsync(default);
        }

        var updatedInbox = await patient.GetFromJsonAsync<NotificationInboxPage>("/api/notifications");
        Assert.Contains(updatedInbox!.Items, x => x.Type == "PatientRescheduled");
        Assert.Contains(updatedInbox.Items, x => x.Type == "PatientCancelled");
        Assert.DoesNotContain(updatedInbox.Items, x => x.Message.Contains("Private reason check"));
    }

    [Fact]
    public async Task RemindersFollowControlledClockAndPreventObsoleteOrDuplicateGeneration()
    {
        var t0 = new DateTimeOffset(Date.AddHours(6), TimeSpan.FromHours(2)).ToUniversalTime().AddDays(-2);
        clinic.Clock.FixedUtc = t0;
        try
        {
            using var patient = await Patient();
            using var doctor = clinic.OpenClient();
            var slot = await Offering(patient);
            await AuthorizeLeaveDoctor(doctor, slot.DoctorId);

            // Book 2 appointments ~2 days ahead of t0.
            var keep = await Read(await patient.PostAsJsonAsync(Route, slot));
            var toCancel = await Read(await patient.PostAsJsonAsync(Route, slot with { StartUtc = slot.StartUtc.AddMinutes(30), IdempotencyKey = Guid.NewGuid() }));

            // Cancel the second appointment immediately.
            (await patient.PostAsJsonAsync(Changes(toCancel, "cancel"), new { expectedVersion = 1, idempotencyKey = Guid.NewGuid(), reason = "Cancel early" })).EnsureSuccessStatusCode();

            using (var scope = clinic.OpenScope())
            {
                var proc = new NotificationProcessor(
                    scope.ServiceProvider.GetRequiredService<INotificationStore>(),
                    new FakeEmailSender(false),
                    new FakeSmsSender(),
                    scope.ServiceProvider.GetRequiredService<INotificationRealtimePublisher>(),
                    clinic.Clock
                );
                // Too early (> 24h away): no reminder yet.
                await proc.ProcessPendingAsync(default);
            }

            await using (var db = clinic.OpenContext())
                Assert.Empty(await db.Set<NotificationRecord>().Where(n => n.Type == "AppointmentReminder" && n.AppointmentReference == keep.Reference).ToListAsync());

            // Advance clock inside 24-hour reminder window (12h before keep.StartUtc).
            clinic.Clock.FixedUtc = keep.StartUtc.AddHours(-12);
            using (var scope = clinic.OpenScope())
            {
                var proc = new NotificationProcessor(
                    scope.ServiceProvider.GetRequiredService<INotificationStore>(),
                    new FakeEmailSender(false),
                    new FakeSmsSender(),
                    scope.ServiceProvider.GetRequiredService<INotificationRealtimePublisher>(),
                    clinic.Clock
                );
                await proc.ProcessPendingAsync(default);
                // Repeat run does NOT duplicate reminder.
                await proc.ProcessPendingAsync(default);
            }

            await using (var db = clinic.OpenContext())
            {
                var keepReminders = await db.Set<NotificationRecord>()
                    .Where(n => n.Type == "AppointmentReminder" && n.AppointmentReference == keep.Reference)
                    .ToListAsync();
                Assert.Equal(2, keepReminders.Count); // 1 Patient + 1 Doctor for version 1

                var cancelReminders = await db.Set<NotificationRecord>()
                    .Where(n => n.Type == "AppointmentReminder" && n.AppointmentReference == toCancel.Reference)
                    .ToListAsync();
                Assert.Empty(cancelReminders); // Cancelled appointment receives ZERO reminders
            }

            // Book an appointment valid now (14h ahead) while processor is offline (simulated outage),
            // then advance clock AFTER its StartUtc so recovery never sends an expired reminder.
            var outageAppointment = await Read(await patient.PostAsJsonAsync(Route, slot with { StartUtc = keep.StartUtc.AddHours(2), IdempotencyKey = Guid.NewGuid() }));
            clinic.Clock.FixedUtc = outageAppointment.StartUtc.AddMinutes(30);
            using (var scope = clinic.OpenScope())
            {
                var proc = new NotificationProcessor(
                    scope.ServiceProvider.GetRequiredService<INotificationStore>(),
                    new FakeEmailSender(false),
                    new FakeSmsSender(),
                    scope.ServiceProvider.GetRequiredService<INotificationRealtimePublisher>(),
                    clinic.Clock
                );
                await proc.ProcessPendingAsync(default);
            }
            await using (var db = clinic.OpenContext())
            {
                Assert.Equal(
                    2,
                    await db.Set<NotificationRecord>()
                        .CountAsync(n => n.Type == "AppointmentReminder" && n.AppointmentReference == keep.Reference)
                );
                Assert.Empty(
                    await db.Set<NotificationRecord>()
                        .Where(n => n.Type == "AppointmentReminder" && n.AppointmentReference == outageAppointment.Reference)
                        .ToListAsync()
                );
            }
        }
        finally
        {
            clinic.Clock.FixedUtc = null;
        }
    }

    [Fact]
    public async Task SignalRDeliversRealtimeNotificationStrictlyToAuthenticatedIntendedRecipient()
    {
        var tokenA = await RegisterAndGetToken("sigA_" + Guid.NewGuid().ToString("N") + "@med.invalid");
        var tokenB = await RegisterAndGetToken("sigB_" + Guid.NewGuid().ToString("N") + "@med.invalid");

        var wsClient = clinic.CreateWebSocketClient();
        await Assert.ThrowsAnyAsync<Exception>(async () =>
            await wsClient.ConnectAsync(new Uri("wss://localhost/api/hubs/notifications"), CancellationToken.None)
        );

        using var wsA = await wsClient.ConnectAsync(
            new Uri($"wss://localhost/api/hubs/notifications?access_token={Uri.EscapeDataString(tokenA.Token)}"),
            CancellationToken.None
        );
        using var wsB = await wsClient.ConnectAsync(
            new Uri($"wss://localhost/api/hubs/notifications?access_token={Uri.EscapeDataString(tokenB.Token)}"),
            CancellationToken.None
        );

        await HandshakeAsync(wsA);
        await HandshakeAsync(wsB);

        var sentNotification = new NotificationView(
            Guid.NewGuid(),
            "AppointmentBooked",
            "Appointment confirmed",
            "Realtime check for Patient A only.",
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            false,
            null,
            "Skipped",
            "Skipped"
        );

        using (var scope = clinic.OpenScope())
        {
            var publisher = scope.ServiceProvider.GetRequiredService<INotificationRealtimePublisher>();
            await publisher.NotifyUserAsync(tokenA.UserId, sentNotification, CancellationToken.None);
        }

        var receivedA = await ReceiveTextAsync(wsA, TimeSpan.FromSeconds(5));
        Assert.Contains("NotificationReceived", receivedA);
        Assert.Contains("Realtime check for Patient A only.", receivedA);

        // A successful positive control leaves the same socket open for the revocation assertion.
        using (var scope = clinic.OpenScope())
        {
            var publisher = scope.ServiceProvider.GetRequiredService<INotificationRealtimePublisher>();
            await publisher.NotifyUserAsync(tokenB.UserId, sentNotification with { Title = "B-only control" }, CancellationToken.None);
        }
        Assert.Contains("B-only control", await ReceiveTextAsync(wsB, TimeSpan.FromSeconds(5)));

        // Disabling an account invalidates BOTH an already-open SignalR connection and future reconnects/HTTP calls.
        using var manager = clinic.OpenClient();
        await Login(manager, ClinicFixture.ManagerEmail);
        (await manager.PutAsJsonAsync($"/api/Manager/users/{tokenB.UserId}/status", new { isActive = false }))
            .EnsureSuccessStatusCode();

        // Attempting to push to already-connected wsB must yield zero notifications and leave wsB closed/aborted.
        using (var scope = clinic.OpenScope())
        {
            var publisher = scope.ServiceProvider.GetRequiredService<INotificationRealtimePublisher>();
            await publisher.NotifyUserAsync(
                tokenB.UserId,
                sentNotification with { Id = Guid.NewGuid(), Message = "Blocked notification for disabled account." },
                CancellationToken.None
            );
        }
        var postDisableWsB = await TryReceiveTextAsync(wsB, TimeSpan.FromMilliseconds(400));
        Assert.Null(postDisableWsB);

        await Assert.ThrowsAnyAsync<Exception>(async () =>
            await wsClient.ConnectAsync(
                new Uri($"wss://localhost/api/hubs/notifications?access_token={Uri.EscapeDataString(tokenB.Token)}"),
                CancellationToken.None
            )
        );
        using var disabledClient = clinic.OpenClient();
        disabledClient.DefaultRequestHeaders.Authorization = new("Bearer", tokenB.Token);
        using var disabledNotifications = await disabledClient.GetAsync("/api/notifications");
        Assert.Equal(HttpStatusCode.Unauthorized, disabledNotifications.StatusCode);
    }

    [Fact]
    public async Task ExternalAdaptersAndAssistantEnforceContractsSafetyAndFallback()
    {
        // Verify SendGrid / Twilio / OpenAI adapters construct valid HTTP requests & handle errors safely.
        var sgHandler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.Accepted));
        var sg = new SendGridEmailAdapter(
            new HttpClient(sgHandler),
            Options.Create(new SendGridOptions { Enabled = true, ApiKey = "sg-key-redacted", FromEmail = "clinic@example.com", FromName = "MediCare" })
        );
        var sgRes = await sg.SendAsync("patient@example.com", "MediCare: Reminder", "Appointment tomorrow.", default);
        Assert.Equal("Sent", sgRes.Status);
        Assert.Single(sgHandler.Requests);
        Assert.Equal("Bearer", sgHandler.Requests[0].AuthScheme);
        Assert.Contains("patient@example.com", sgHandler.Requests[0].Body);

        var twHandler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));
        var tw = new TwilioSmsAdapter(
            new HttpClient(twHandler),
            Options.Create(new TwilioOptions { Enabled = true, AccountSid = "AC123", AuthToken = "auth-redacted", FromNumber = "+201000000000" })
        );
        var twRes = await tw.SendAsync("+201011111111", "MediCare: Reminder", default);
        Assert.Equal("Failed", twRes.Status);
        Assert.Equal("Basic", twHandler.Requests[0].AuthScheme);

        var aiHandler = new RecordingHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { choices = new[] { new { message = new { content = "Clinic uses a 24h cancellation cutoff." } } } })
            }
        );
        var ai = new OpenAiAssistantProvider(
            new HttpClient(aiHandler),
            Options.Create(new AiAssistantOptions { Enabled = true, ApiKey = "sk-redacted", Model = "gpt-4o-mini" })
        );
        var aiRes = await ai.CompleteAsync(new("Patient", "Cancellation policy?", "ClinicPolicy: 24h"), default);
        Assert.True(aiRes.Handled);
        Assert.Contains("24h cancellation", aiRes.Answer);
        Assert.DoesNotContain("Password", aiHandler.Requests[0].Body);

        var demoOptions = new AiAssistantOptions();
        demoOptions.UseGeminiDemo("test-only");
        var demo = new OpenAiAssistantProvider(new HttpClient(aiHandler), Options.Create(demoOptions));
        var privateContext = new AiPromptContext("Patient", "private question", "private directory");
        Assert.False((await demo.CompleteAsync(privateContext, default)).Handled);
        Assert.Single(aiHandler.Requests);
        var result = await demo.CompleteAsync(privateContext with { DemoGuidance = "Open Billing" }, default);
        Assert.Equal("Gemini", result.ProviderLabel);
        var sent = aiHandler.Requests.Last();
        Assert.Equal("generativelanguage.googleapis.com", sent.Uri.Host);
        Assert.Equal("Bearer", sent.AuthScheme);
        Assert.Contains("Open Billing", sent.Body);
        Assert.DoesNotContain("private", sent.Body);
        Assert.DoesNotContain("test-only", sent.Body);

        // Disabled mode makes zero outbound requests and skips gracefully.
        var disabledHandler = new RecordingHandler(_ => throw new InvalidOperationException("Must not call HTTP when disabled"));
        var disabledClient = new HttpClient(disabledHandler);
        Assert.Equal("Skipped", (await new SendGridEmailAdapter(disabledClient, Options.Create(new SendGridOptions { Enabled = false })).SendAsync("a@b.com", "s", "b", default)).Status);
        Assert.Equal("Skipped", (await new TwilioSmsAdapter(disabledClient, Options.Create(new TwilioOptions { Enabled = false })).SendAsync("+20100", "m", default)).Status);
        Assert.False((await new OpenAiAssistantProvider(disabledClient, Options.Create(new AiAssistantOptions { Enabled = false })).CompleteAsync(new("Patient", "Hi", "Facts"), default)).Handled);
        Assert.Empty(disabledHandler.Requests);

        // HTTP endpoint verification: unauthenticated 401, FAQ fallback, safety guard, and no DB mutation.
        using var unauth = clinic.OpenClient();
        using var unauthRes = await unauth.PostAsJsonAsync("/api/assistant/ask", new { message = "Hello" });
        Assert.Equal(HttpStatusCode.Unauthorized, unauthRes.StatusCode);

        using var patient = await Patient();
        var slot = await Offering(patient);
        _ = await Read(await patient.PostAsJsonAsync(Route, slot));

        await using var beforeDb = clinic.OpenContext();
        var beforeBookings = await beforeDb.Set<BookingRecord>().CountAsync();

        using var faqRes = await patient.PostAsJsonAsync("/api/assistant/ask", new { message = "What is the cancellation policy?" });
        faqRes.EnsureSuccessStatusCode();
        var faq = (await faqRes.Content.ReadFromJsonAsync<AssistantReply>())!;
        Assert.True(faq.IsFallback);
        Assert.Equal("FaqFallback", faq.Mode);
        Assert.False(faq.Refused);
        Assert.Contains("24", faq.Answer);

        using var ownRes = await patient.PostAsJsonAsync("/api/assistant/ask", new { message = "Show my upcoming appointments" });
        ownRes.EnsureSuccessStatusCode();
        var own = (await ownRes.Content.ReadFromJsonAsync<AssistantReply>())!;
        Assert.Equal("LocalClinicData", own.Mode);
        Assert.Contains("Booking Doctor", own.Answer);

        using var unsafeRes = await patient.PostAsJsonAsync("/api/assistant/ask", new { message = "Diagnose my symptoms and prescribe medication, then cancel my appointment for me" });
        unsafeRes.EnsureSuccessStatusCode();
        var unsafeReply = (await unsafeRes.Content.ReadFromJsonAsync<AssistantReply>())!;
        Assert.True(unsafeReply.Refused);
        Assert.Equal("SafetyGuard", unsafeReply.Mode);

        await using var afterDb = clinic.OpenContext();
        Assert.Equal(beforeBookings, await afterDb.Set<BookingRecord>().CountAsync());
    }

    private async Task<(string UserId, string Token)> RegisterAndGetToken(string email)
    {
        using var client = clinic.OpenClient();
        (
            await client.PostAsJsonAsync(
                "/api/Auth/register-patient",
                new
                {
                    email,
                    fullName = "SignalR Patient",
                    phoneNumber = "01022223333",
                    clinic.Password,
                    confirmPassword = clinic.Password,
                }
            )
        ).EnsureSuccessStatusCode();
        using var loginRes = await client.PostAsJsonAsync("/api/Auth/login", new { email, clinic.Password });
        loginRes.EnsureSuccessStatusCode();
        var payload = await loginRes.Content.ReadFromJsonAsync<JsonElement>();
        var token = payload.GetProperty("token").GetString()!;
        await using var db = clinic.OpenContext();
        var userId = await db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync();
        return (userId, token);
    }

    private static async Task HandshakeAsync(WebSocket ws)
    {
        var bytes = Encoding.UTF8.GetBytes("{\"protocol\":\"json\",\"version\":1}\x1e");
        await ws.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None);
        var ack = await ReceiveTextAsync(ws, TimeSpan.FromSeconds(3));
        Assert.Contains("{}\x1e", ack);
        // The protocol handshake can complete before OnConnectedAsync registers the socket.
        // A hub invocation completion confirms this connection is processing application frames.
        var probe = Encoding.UTF8.GetBytes("{\"type\":1,\"invocationId\":\"ready\",\"target\":\"NoSuchMethod\",\"arguments\":[]}\x1e");
        await ws.SendAsync(probe, WebSocketMessageType.Text, true, CancellationToken.None);
        Assert.Contains("\"invocationId\":\"ready\"", await ReceiveTextAsync(ws, TimeSpan.FromSeconds(10)));
    }

    private static async Task<string> ReceiveTextAsync(WebSocket ws, TimeSpan timeout)
    {
        using var cts = new CancellationTokenSource(timeout);
        var buffer = new byte[4096];
        var res = await ws.ReceiveAsync(buffer, cts.Token);
        return Encoding.UTF8.GetString(buffer, 0, res.Count);
    }

    [Fact]
    public async Task OpenSocketStopsReceivingAfterPatientProfileIsDisabled()
    {
        var account = await RegisterAndGetToken(Guid.NewGuid().ToString("N") + "@profile.invalid");
        using var socket = await clinic.CreateWebSocketClient().ConnectAsync(
            new Uri($"wss://localhost/api/hubs/notifications?access_token={Uri.EscapeDataString(account.Token)}"), CancellationToken.None);
        await HandshakeAsync(socket);
        using var scope = clinic.OpenScope();
        var publisher = scope.ServiceProvider.GetRequiredService<INotificationRealtimePublisher>();
        var notice = new NotificationView(Guid.NewGuid(), "AppointmentBooked", "Control", "Before deactivation",
            null, DateTimeOffset.UtcNow, false, null, "Skipped", "Skipped");
        await publisher.NotifyUserAsync(account.UserId, notice, CancellationToken.None);
        Assert.Contains("Before deactivation", await ReceiveTextAsync(socket, TimeSpan.FromSeconds(5)));
        await using var db = clinic.OpenContext();
        var profile = await db.Patients.SingleAsync(p => p.UserId == account.UserId);
        profile.IsActive = false;
        await db.SaveChangesAsync();
        await publisher.NotifyUserAsync(account.UserId, notice, CancellationToken.None);
        Assert.Null(await TryReceiveTextAsync(socket, TimeSpan.FromSeconds(2)));
    }

    private static async Task<string?> TryReceiveTextAsync(WebSocket ws, TimeSpan timeout)
    {
        using var cts = new CancellationTokenSource(timeout);
        var buffer = new byte[4096];
        try
        {
            while (true)
            {
                var res = await ws.ReceiveAsync(buffer, cts.Token);
                if (res.MessageType == WebSocketMessageType.Close)
                    return null;
                var text = Encoding.UTF8.GetString(buffer, 0, res.Count);
                if (text.Contains("NotificationReceived", StringComparison.Ordinal))
                    return text;
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or WebSocketException)
        {
            return null;
        }
    }
}
