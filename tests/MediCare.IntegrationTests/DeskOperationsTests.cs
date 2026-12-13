using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MediCare.Data.Booking;
using MediCare.Services.Booking;
using MediCare.Services.Operations;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MediCare.IntegrationTests;

public sealed class DeskOperationsTests(ClinicFixture fixture)
    : BookingTestBase(fixture),
        IClassFixture<ClinicFixture>
{
    [Fact]
    public async Task AssistedProfilesAreSeparateAndReplayPreservesConsentAndActor()
    {
        using var desk = await Desk();
        using var patient = await Patient();
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await patient.GetAsync(Profiles + "?q=Booking")).StatusCode
        );
        var profile = new RegisterProfile("Clinic Only", "01234561234", "clinic@desk.invalid");
        var writes = await Task.WhenAll(
            desk.PostAsJsonAsync(Profiles, profile),
            desk.PostAsJsonAsync(Profiles, profile)
        );
        var created = await Assert
            .Single(writes, r => r.IsSuccessStatusCode)
            .Content.ReadFromJsonAsync<DeskPatient>();
        Assert.Single(writes, r => r.StatusCode == HttpStatusCode.Conflict);
        var found = await desk.GetFromJsonAsync<List<DeskPatient>>(Profiles + "?q=01234561234");
        Assert.Equal(created, Assert.Single(found!));
        var offering = await Offering(desk);
        var path = $"{Profiles}/{created!.Id}/bookings";
        var booked = await Read(await desk.PostAsJsonAsync(path, offering));
        Assert.Equal(booked, await Read(await desk.PostAsJsonAsync(path, offering)));
        Assert.Equal(
            HttpStatusCode.Conflict,
            (await patient.PostAsJsonAsync(Route, offering)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await desk.PostAsJsonAsync(path, offering with { Consent = false })).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await patient.GetAsync(Route + "/" + booked.Reference)).StatusCode
        );
        await using var db = clinic.OpenContext();
        Assert.Null((await db.Patients.FindAsync(created.Id))!.UserId);
        var record = await db.Set<BookingRecord>()
            .SingleAsync(b => b.Reference == booked.Reference);
        Assert.True(
            await db.UserRoles.AnyAsync(r =>
                r.UserId == record.ActorId
                && db.Roles.Any(role => role.Id == r.RoleId && role.Name == "Receptionist")
            )
        );
        Assert.Equal(
            "ReceptionBooked",
            await db.Set<BookingEvent>()
                .Where(e => e.AppointmentId == record.AppointmentId)
                .Select(e => e.Kind)
                .SingleAsync()
        );
    }

    [Fact]
    public async Task AttendanceIsVersionedOwnedAtomicAndDistinct()
    {
        using var patient = await Patient();
        using var desk = await Desk();
        using var doctor = clinic.OpenClient();
        using var otherDoctor = clinic.OpenClient();
        var slot = await Offering(patient);
        await AuthorizeLeaveDoctor(doctor, slot.DoctorId);
        await AuthorizeLeaveDoctor(otherDoctor, (await Offering(patient)).DoctorId);
        var receipts = new List<Receipt>();
        for (int i = 0; i < 4; i++)
            receipts.Add(
                await Read(
                    await patient.PostAsJsonAsync(
                        Route,
                        slot with
                        {
                            StartUtc = slot.StartUtc.AddMinutes(30 * i),
                            IdempotencyKey = Guid.NewGuid(),
                        }
                    )
                )
            );
        var a = receipts[0];
        var b = receipts[1];
        var c = receipts[2];
        var d = receipts[3];
        Assert.Equal(HttpStatusCode.Conflict, (await Act(desk, a, "check-in", 1)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Act(patient, a, "check-in", 1)).StatusCode);
        try
        {
            clinic.Clock.FixedUtc = a.StartUtc.AddMinutes(-15);
            Assert.Equal(HttpStatusCode.Conflict, (await Act(desk, a, "no-show", 1)).StatusCode);
            foreach (var visit in receipts.Take(3))
                await Read(await Act(desk, visit, "check-in", 1));
            Assert.Equal(HttpStatusCode.Conflict, (await Act(desk, a, "check-in", 1)).StatusCode);
            var queue = await doctor.GetFromJsonAsync<JsonElement>("/api/desk/visits?waiting=true");
            Assert.Equal(3, queue.GetProperty("items").GetArrayLength());
            Assert.Equal(
                a.Reference,
                queue.GetProperty("items")[0].GetProperty("reference").GetGuid()
            );
            var other = await otherDoctor.GetFromJsonAsync<JsonElement>(
                "/api/desk/visits?waiting=true"
            );
            Assert.Empty(other.GetProperty("items").EnumerateArray());
            Assert.Equal(
                HttpStatusCode.Forbidden,
                (await Act(otherDoctor, a, "start", 2)).StatusCode
            );
            Assert.Equal(HttpStatusCode.Forbidden, (await Act(desk, a, "start", 2)).StatusCode);
            Assert.Equal(
                HttpStatusCode.BadRequest,
                (await Act(desk, c, "arrived-not-seen", 2)).StatusCode
            );
            await Read(await Act(desk, c, "arrived-not-seen", 2, "Patient left"));
            var racing = await Task.WhenAll(Act(doctor, a, "start", 2), Act(doctor, b, "start", 2));
            Assert.Single(racing, x => x.StatusCode == HttpStatusCode.Conflict);
            var started = await Read(Assert.Single(racing, x => x.IsSuccessStatusCode));
            Assert.Equal(
                HttpStatusCode.Conflict,
                (await Act(doctor, started, "complete", 2)).StatusCode
            );
            await using var db = clinic.OpenContext();
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE BookingEvents ADD CONSTRAINT CK_DeskRollback CHECK (Kind <> 'Completed')"
            );
            try
            {
                await Assert.ThrowsAsync<DbUpdateException>(() =>
                    Act(doctor, started, "complete", 3)
                );
            }
            finally
            {
                await db.Database.ExecuteSqlRawAsync(
                    "ALTER TABLE BookingEvents DROP CONSTRAINT CK_DeskRollback"
                );
            }
            clinic.Clock.FixedUtc = d.EndUtc.AddMinutes(5);
            var complete = await Read(await Act(doctor, started, "complete", 3));
            Assert.Equal("Completed", complete.Status);
            Assert.Equal(started.Fee, complete.Fee);
            Assert.Equal(started.StartUtc, complete.StartUtc);
            var history = await patient.GetFromJsonAsync<JsonElement>(
                $"/api/appointments/{complete.Reference}/history"
            );
            Assert.Equal(3, history.GetArrayLength());
            Assert.Equal("NoShow", (await Read(await Act(desk, d, "no-show", 1))).Status);
            Assert.Equal(HttpStatusCode.Conflict, (await Act(desk, c, "no-show", 3)).StatusCode);
            var events = await db.Set<BookingEvent>()
                .Where(e => e.Booking.Reference == complete.Reference)
                .OrderBy(e => e.Version)
                .ToListAsync();
            Assert.Equal(
                new[] { "AppointmentBooked", "CheckedIn", "InProgress", "Completed" },
                events.Select(e => e.Kind)
            );
            Assert.Equal(clinic.Clock.FixedUtc, events.Last().CreatedUtc);
        }
        finally
        {
            clinic.Clock.FixedUtc = null;
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CheckInSerializesAgainstCancellationOrApprovedLeave(bool leave)
    {
        using var patient = await Patient();
        using var desk = await Desk();
        using var doctor = clinic.OpenClient();
        using var manager = clinic.OpenClient();
        await Login(manager, ClinicFixture.ManagerEmail);
        await using var db = clinic.OpenContext();
        await db.Database.ExecuteSqlRawAsync("UPDATE ClinicSettings SET CancellationHours=0");
        try
        {
            var slot = await Offering(patient);
            var booked = await Read(await patient.PostAsJsonAsync(Route, slot));
            clinic.Clock.FixedUtc = booked.StartUtc.AddHours(-1);
            Func<Task<HttpResponseMessage>> competitor;
            if (leave)
            {
                await AuthorizeLeaveDoctor(doctor, slot.DoctorId);
                var submitted = await doctor.PostAsJsonAsync(
                    "/api/leave",
                    new SubmitLeave(Date.AddHours(9), Date.AddHours(10), "Doctor absent")
                );
                submitted.EnsureSuccessStatusCode();
                var request = (await submitted.Content.ReadFromJsonAsync<LeaveView>())!;
                var impact = (
                    await manager.GetFromJsonAsync<LeaveImpact>($"/api/leave/{request.Id}/impact")
                )!;
                competitor = () =>
                    manager.PostAsJsonAsync(
                        $"/api/leave/{request.Id}/approve",
                        new LeaveDecision(1, "Reviewed", impact.Revision, true)
                    );
            }
            else
                competitor = () =>
                    patient.PostAsJsonAsync(
                        Changes(booked, "cancel"),
                        new ChangeRequest(1, Guid.NewGuid(), null)
                    );
            var results = await Task.WhenAll(Act(desk, booked, "check-in", 1), competitor());
            Assert.Single(results, x => x.StatusCode == HttpStatusCode.OK);
            Assert.Single(results, x => x.StatusCode == HttpStatusCode.Conflict);
            var record = await db.Set<BookingRecord>()
                .Include(x => x.Appointment)
                .SingleAsync(x => x.Reference == booked.Reference);
            Assert.Equal(2, record.Version);
            Assert.Equal(
                results[0].IsSuccessStatusCode ? "CheckedIn" : "Cancelled",
                record.Appointment.Status.ToString()
            );
            Assert.Single(
                await db.Set<AppointmentChange>()
                    .Where(h => h.AppointmentId == record.AppointmentId)
                    .ToListAsync()
            );
        }
        finally
        {
            clinic.Clock.FixedUtc = null;
            await db.Database.ExecuteSqlRawAsync("UPDATE ClinicSettings SET CancellationHours=24");
        }
    }

    [Fact]
    public async Task StaffKeyCannotBookTwoDifferentPatientsOnSeparateDoctors()
    {
        using var desk = await Desk();
        var people = new List<DeskPatient>();
        foreach (var suffix in new[] { "1", "2" })
        {
            var response = await desk.PostAsJsonAsync(
                Profiles,
                new RegisterProfile("Independent patient " + suffix, "0123456780" + suffix, null)
            );
            response.EnsureSuccessStatusCode();
            people.Add((await response.Content.ReadFromJsonAsync<DeskPatient>())!);
        }
        var first = await Offering(desk);
        var other = (await Offering(desk)) with { IdempotencyKey = first.IdempotencyKey };
        var submissions = await Task.WhenAll(
            desk.PostAsJsonAsync($"{Profiles}/{people[0].Id}/bookings", first),
            desk.PostAsJsonAsync($"{Profiles}/{people[1].Id}/bookings", other)
        );
        var saved = await Read(Assert.Single(submissions, x => x.IsSuccessStatusCode));
        Assert.Single(submissions, x => x.StatusCode == HttpStatusCode.Conflict);
        await using var db = clinic.OpenContext();
        var record = await db.Set<BookingRecord>()
            .Include(b => b.Appointment)
            .SingleAsync(b => b.IdempotencyKey == first.IdempotencyKey);
        Assert.Equal(saved.Reference, record.Reference);
        Assert.Equal(saved.PatientId, record.Appointment.PatientId);
    }

    [Fact]
    public async Task SwaggerGeneratesDocumentAndUiWithAllDeskRoutes()
    {
        using var devHost = clinic.OpenDevelopmentHost();
        using var client = devHost.CreateClient();
        using var docResponse = await client.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, docResponse.StatusCode);
        var doc = await docResponse.Content.ReadFromJsonAsync<JsonElement>();
        var paths = doc.GetProperty("paths");
        Assert.True(paths.GetProperty("/api/desk/patients").TryGetProperty("get", out _));
        Assert.True(paths.GetProperty("/api/desk/patients").TryGetProperty("post", out _));
        Assert.True(paths.GetProperty("/api/desk/visits").TryGetProperty("get", out _));
        Assert.True(paths.GetProperty("/api/finance/charges").TryGetProperty("get", out _));
        Assert.True(paths.GetProperty("/api/Manager/dashboard").TryGetProperty("get", out _));
        Assert.True(paths.GetProperty("/api/Manager/users").TryGetProperty("get", out _));
        Assert.True(paths.GetProperty("/api/notifications").TryGetProperty("get", out _));
        Assert.True(paths.GetProperty("/api/notifications/read-all").TryGetProperty("post", out _));
        Assert.True(paths.GetProperty("/api/assistant/ask").TryGetProperty("post", out _));
        foreach (
            var path in new[]
            {
                "/api/desk/patients/{id}/bookings",
                "/api/desk/visits/{reference}/attendance/{actionName}",
                "/api/desk/visits/{reference}/consultation/{actionName}",
                "/api/desk/visits/{reference}/check-in",
                "/api/desk/visits/{reference}/no-show",
                "/api/desk/visits/{reference}/arrived-not-seen",
                "/api/desk/visits/{reference}/start",
                "/api/desk/visits/{reference}/complete",
            }
        )
        {
            Assert.True(paths.TryGetProperty(path, out var item), $"Missing OpenAPI path: {path}");
            Assert.True(item.TryGetProperty("post", out _), $"Missing POST on {path}");
        }
        using var uiResponse = await client.GetAsync("/swagger/index.html");
        Assert.Equal(HttpStatusCode.OK, uiResponse.StatusCode);
        Assert.Contains("Swagger UI", await uiResponse.Content.ReadAsStringAsync());
    }
}
