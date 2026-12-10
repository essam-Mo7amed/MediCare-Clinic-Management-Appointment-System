using System.Net;
using System.Net.Http.Json;
using DepiProject.Model.Enums;
using MediCare.Data.Booking;
using MediCare.Data.Operations;
using MediCare.Services.Booking;
using MediCare.Services.Operations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MediCare.IntegrationTests;

public sealed partial class LeaveTests
{
    private async Task<LeaveView> RequestLeave(HttpClient doctor, int doctorId)
    {
        await AuthorizeLeaveDoctor(doctor, doctorId);
        var response = await doctor.PostAsJsonAsync(
            "/api/leave",
            new SubmitLeave(Date.AddHours(9), Date.AddHours(10), "Private absence")
        );
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<LeaveView>())!;
    }

    private async Task<HttpClient> Reception(HttpClient manager)
    {
        var email = Guid.NewGuid().ToString("N") + "@leave.invalid";
        (
            await manager.PostAsJsonAsync(
                "/api/Manager/create-receptionist",
                new
                {
                    email,
                    fullName = "Test Receptionist",
                    clinic.Password,
                }
            )
        ).EnsureSuccessStatusCode();
        var client = clinic.OpenClient();
        await Login(client, email);
        return client;
    }

    private static async Task<LeaveDecision> Acknowledge(HttpClient manager, Guid id)
    {
        var impact = (await manager.GetFromJsonAsync<LeaveImpact>($"/api/leave/{id}/impact"))!;
        return new(1, "Reviewed appointment impact", impact.Revision, true);
    }

    [Theory]
    [InlineData("booking")]
    [InlineData("reschedule")]
    [InlineData("cancel")]
    [InlineData("approve")]
    public async Task ApprovalAndCompetingWritesCommitOneValidOutcome(string competitor)
    {
        using var patient = await Patient();
        using var doctor = clinic.OpenClient();
        using var manager = clinic.OpenClient();
        await Login(manager, ClinicFixture.ManagerEmail);
        var input = await Offering(patient);
        var first = await Read(
            await patient.PostAsJsonAsync(
                Route,
                input with
                {
                    StartUtc = input.StartUtc.AddMinutes(competitor == "cancel" ? 0 : 60),
                }
            )
        );
        var leave = await RequestLeave(doctor, input.DoctorId);
        var path = $"/api/leave/{leave.Id}/approve";
        var decision = await Acknowledge(manager, leave.Id);
        var approval = manager.PostAsJsonAsync(path, decision);
        var other = competitor switch
        {
            "booking" => patient.PostAsJsonAsync(
                Route,
                input with
                {
                    IdempotencyKey = Guid.NewGuid(),
                }
            ),
            "reschedule" => patient.PostAsJsonAsync(
                Changes(first, "reschedule"),
                Move(first, input, -60)
            ),
            "cancel" => patient.PostAsJsonAsync(
                Changes(first, "cancel"),
                new ChangeRequest(1, Guid.NewGuid(), null)
            ),
            _ => manager.PostAsJsonAsync(path, decision),
        };
        var results = await Task.WhenAll(approval, other);
        Assert.Single(results, x => x.StatusCode == HttpStatusCode.OK);
        Assert.Single(results, x => x.StatusCode == HttpStatusCode.Conflict);
        await using var db = clinic.OpenContext();
        var state = await db.Set<DoctorLeave>()
            .Where(x => x.Id == leave.Id)
            .Select(x => x.State)
            .SingleAsync();
        bool approved = state == "Approved";
        Assert.Equal(results[0].IsSuccessStatusCode || competitor == "approve", approved);
        var count = await db.Appointments.CountAsync(x =>
            x.DoctorId == input.DoctorId
            && x.Status == AppointmentStatus.Confirmed
            && x.StartUtc < leave.EndUtc
            && x.EndUtc > leave.StartUtc
        );
        Assert.Equal(!approved && competitor is "booking" or "reschedule" ? 1 : 0, count);
        var tasks = await db.Set<LeaveContact>().CountAsync(x => x.LeaveId == leave.Id);
        Assert.Equal(approved && competitor == "cancel" ? 1 : 0, tasks);
        Assert.Equal(
            tasks,
            await db.Set<BookingEvent>()
                .CountAsync(x => x.DoctorId == input.DoctorId && x.Kind == "ClinicCancelled")
        );
    }

    [Fact]
    public async Task RollbackDeadlineAndLeaveAuthorization()
    {
        using var patient = await Patient();
        using var doctor = clinic.OpenClient();
        using var stranger = clinic.OpenClient();
        using var manager = clinic.OpenClient();
        await Login(manager, ClinicFixture.ManagerEmail);
        var initial = await Offering(patient);
        var receipt = await Read(await patient.PostAsJsonAsync(Route, initial));
        var leave = await RequestLeave(doctor, initial.DoctorId);
        var path = "/api/leave/" + leave.Id;
        var other = await Offering(patient);
        await AuthorizeLeaveDoctor(stranger, other.DoctorId);
        Assert.Empty((await stranger.GetFromJsonAsync<LeaveView[]>("/api/leave/mine"))!);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (
                await stranger.PostAsJsonAsync(
                    path + "/withdraw",
                    new LeaveDecision(1, "wrong doctor")
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await patient.GetAsync(path + "/history")).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await patient.PostAsJsonAsync(
                    "/api/leave",
                    new SubmitLeave(Date, Date.AddDays(1), "test")
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await doctor.PutAsJsonAsync(
                    $"/api/scheduling/doctor/{initial.DoctorId}/offerings/1",
                    new
                    {
                        durationMinutes = 40,
                        fee = 50,
                        active = true,
                    }
                )
            ).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Conflict,
            (
                await manager.PutAsJsonAsync(
                    $"/api/scheduling/doctor/{initial.DoctorId}/offerings/1",
                    new
                    {
                        durationMinutes = 40,
                        fee = 50,
                        active = true,
                    }
                )
            ).StatusCode
        );
        await using var db = clinic.OpenContext();
        var actor = await db
            .Users.Where(u => u.Email == ClinicFixture.ManagerEmail)
            .Select(u => u.Id)
            .SingleAsync();
        var decision = await Acknowledge(manager, leave.Id);
        await db.Database.ExecuteSqlRawAsync(
            "ALTER TABLE LeaveContacts WITH NOCHECK ADD CONSTRAINT CK_TestContactFailure CHECK (Version < 1)"
        );
        try
        {
            using var scope = clinic.OpenScope();
            await Assert.ThrowsAsync<DbUpdateException>(() =>
                scope
                    .ServiceProvider.GetRequiredService<LeaveService>()
                    .Decide(leave.Id, "Approved", actor, true, decision, default)
            );
        }
        finally
        {
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE LeaveContacts DROP CONSTRAINT CK_TestContactFailure"
            );
        }
        Assert.Equal(
            receipt,
            await patient.GetFromJsonAsync<Receipt>(Route + "/" + receipt.Reference)
        );
        Assert.Empty(await db.Set<LeaveContact>().Where(x => x.LeaveId == leave.Id).ToListAsync());
        Assert.Equal(
            1,
            await db.Set<BookingEvent>().CountAsync(x => x.DoctorId == initial.DoctorId)
        );
        clinic.Clock.FixedUtc = receipt.StartUtc;
        try
        {
            var manual = (await manager.GetFromJsonAsync<LeaveImpact>(path + "/impact"))!;
            Assert.True(Assert.Single(manual.Appointments).Manual);
            Assert.Equal(
                HttpStatusCode.Conflict,
                (
                    await manager.PostAsJsonAsync(
                        path + "/approve",
                        decision with
                        {
                            ImpactRevision = manual.Revision,
                        }
                    )
                ).StatusCode
            );
            clinic.Clock.FixedUtc = receipt.StartUtc.AddHours(-1);
            (
                await manager.PostAsJsonAsync(
                    path + "/approve",
                    await Acknowledge(manager, leave.Id)
                )
            ).EnsureSuccessStatusCode();
        }
        finally
        {
            clinic.Clock.FixedUtc = null;
        }
        Assert.Equal(
            "Cancelled",
            (await patient.GetFromJsonAsync<Receipt>(Route + "/" + receipt.Reference))!.Status
        );
        foreach (var op in new[] { "reject", "withdraw" })
        {
            var pending = await doctor.PostAsJsonAsync(
                "/api/leave",
                new SubmitLeave(Date.AddHours(12), Date.AddHours(13), "private")
            );
            var item = (await pending.Content.ReadFromJsonAsync<LeaveView>())!;
            var response = await (op == "withdraw" ? doctor : manager).PostAsJsonAsync(
                $"/api/leave/{item.Id}/{op}",
                new LeaveDecision(1, "recorded reason")
            );
            response.EnsureSuccessStatusCode();
            Assert.Equal(
                op == "withdraw" ? "Withdrawn" : "Rejected",
                (await response.Content.ReadFromJsonAsync<LeaveView>())!.State
            );
        }
    }

    [Fact]
    public async Task ReplacementRequiresAgreementAndSerializesCompetingStaff()
    {
        using var patient = await Patient();
        using var manager = clinic.OpenClient();
        using var doctor = clinic.OpenClient();
        await Login(manager, ClinicFixture.ManagerEmail);
        using var desk = await Reception(manager);
        using var other = await Reception(manager);
        var initial = await Offering(patient);
        var first = await Read(await patient.PostAsJsonAsync(Route, initial));
        var adjacent = await Read(
            await patient.PostAsJsonAsync(
                Route,
                initial with
                {
                    StartUtc = first.EndUtc,
                    IdempotencyKey = Guid.NewGuid(),
                }
            )
        );
        var leave = await RequestLeave(doctor, initial.DoctorId);
        (
            await manager.PostAsJsonAsync(
                $"/api/leave/{leave.Id}/approve",
                await Acknowledge(manager, leave.Id)
            )
        ).EnsureSuccessStatusCode();
        var tasks = (await desk.GetFromJsonAsync<ContactItem[]>("/api/contact-tasks"))!;
        var task = Assert.Single(tasks, x => x.OriginalReference == first.Reference);
        var path = $"/api/contact-tasks/{task.Id}/attempts";
        var attempt = new ContactRequest(1, Guid.NewGuid(), "Phone", "Unreachable", "no answer");
        var response = await desk.PostAsJsonAsync(path, attempt);
        response.EnsureSuccessStatusCode();
        var replace = new ContactRequest(
            2,
            Guid.NewGuid(),
            "Phone",
            "Accepted",
            "explicit verbal agreement",
            initial.StartUtc.AddHours(1),
            initial.TermsVersion,
            true
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await patient.GetAsync("/api/contact-tasks")).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await desk.PostAsJsonAsync(path, replace with { Agreement = false })).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Conflict,
            (
                await desk.PostAsJsonAsync(path, replace with { StartUtc = initial.StartUtc })
            ).StatusCode
        );
        var alternative = await Offering(patient);
        replace = replace with
        {
            ReplacementDoctorId = alternative.DoctorId,
            TermsVersion = alternative.TermsVersion,
        };
        await using var independent = clinic.OpenContext();
        var actor = await independent
            .Users.Where(u => u.FullName == "Test Receptionist")
            .OrderBy(u => u.Id)
            .Select(u => u.Id)
            .FirstAsync();
        await independent.Database.ExecuteSqlRawAsync(
            "ALTER TABLE ContactAttempts WITH NOCHECK ADD CONSTRAINT CK_TestAttemptFailure CHECK (Outcome <> 'Accepted')"
        );
        try
        {
            using var scope = clinic.OpenScope();
            await Assert.ThrowsAsync<DbUpdateException>(() =>
                scope
                    .ServiceProvider.GetRequiredService<ContactService>()
                    .Act(task.Id, actor, replace, default)
            );
        }
        finally
        {
            await independent.Database.ExecuteSqlRawAsync(
                "ALTER TABLE ContactAttempts DROP CONSTRAINT CK_TestAttemptFailure"
            );
        }
        Assert.False(
            await independent.Appointments.AnyAsync(x => x.DoctorId == alternative.DoctorId)
        );
        Assert.Equal(
            "Unreachable",
            (await independent.Set<LeaveContact>().FindAsync(task.Id))!.State
        );
        var declinedTask = Assert.Single(tasks, x => x.OriginalReference == adjacent.Reference);
        var decline = attempt with { OperationKey = Guid.NewGuid(), Outcome = "Declined" };
        var declined = (
            await (
                await desk.PostAsJsonAsync(
                    $"/api/contact-tasks/{declinedTask.Id}/attempts",
                    decline
                )
            ).Content.ReadFromJsonAsync<ContactResult>()
        )!;
        Assert.Equal("Declined", declined.State);
        Assert.Null(declined.ReplacementReference);
        var secondKey = replace with { OperationKey = Guid.NewGuid() };
        var results = await Task.WhenAll(
            desk.PostAsJsonAsync(path, replace),
            other.PostAsJsonAsync(path, secondKey)
        );
        var success = Assert.Single(results, x => x.IsSuccessStatusCode);
        Assert.Single(results, x => x.StatusCode == HttpStatusCode.Conflict);
        var saved = (await success.Content.ReadFromJsonAsync<ContactResult>())!;
        var replay = results[0].IsSuccessStatusCode
            ? await desk.PostAsJsonAsync(path, replace)
            : await other.PostAsJsonAsync(path, secondKey);
        Assert.Equal(saved, await replay.Content.ReadFromJsonAsync<ContactResult>());
        Assert.NotNull(saved.ReplacementReference);
        Assert.NotEqual(first.Reference, saved.ReplacementReference);
        await using var db = clinic.OpenContext();
        Assert.Equal(2, await db.Appointments.CountAsync(x => x.DoctorId == initial.DoctorId));
        Assert.Equal(2, await db.Set<ContactAttempt>().CountAsync(x => x.AppointmentId == task.Id));
        Assert.Equal(
            1,
            await db.Set<BookingEvent>()
                .CountAsync(x =>
                    x.DoctorId == alternative.DoctorId && x.Kind == "ReplacementBooked"
                )
        );
        Assert.Equal("Resolved", (await db.Set<LeaveContact>().FindAsync(task.Id))!.State);
        var attempts = (await desk.GetFromJsonAsync<AttemptView[]>(path))!;
        Assert.Equal(new[] { "Unreachable", "Accepted" }, attempts.Select(x => x.Outcome));
        var history = (await patient.GetFromJsonAsync<ChangeEntry[]>(Changes(first, "history")))!;
        Assert.Equal("ClinicCancelled", Assert.Single(history).Operation);
        var related = (
            await patient.GetFromJsonAsync<Guid[]>($"/api/contact-tasks/related/{first.Reference}")
        )!;
        Assert.Equal(saved.ReplacementReference, Assert.Single(related));
        // Upgrade an occupied OPS-01 schema, including a cancelled original and its linked replacement.
        var beforeUpgrade = await OperationalSnapshot(db);
        await db.Database.MigrateAsync();
        Assert.Equal(beforeUpgrade, await OperationalSnapshot(db));
        using var otherPatient = await Patient();
        Assert.Empty(
            (
                await otherPatient.GetFromJsonAsync<Guid[]>(
                    $"/api/contact-tasks/related/{first.Reference}"
                )
            )!
        );
        var availability = await patient.GetStringAsync(
            $"/api/Availability/doctor/{initial.DoctorId}?date={Date:yyyy-MM-dd}&typeId=1"
        );
        Assert.DoesNotContain(first.StartUtc.ToString("O")[..16], availability);
        Assert.DoesNotContain("Private absence", availability);
        Assert.DoesNotContain(
            "Private absence",
            await desk.GetStringAsync("/api/contact-tasks")
        );
        Assert.DoesNotContain(
            "Private absence",
            await patient.GetStringAsync("/api/appointments/mine?view=all")
        );
    }

    private static async Task<List<string>> OperationalSnapshot(DepiProject.Data.DepiDbContext db)
    {
        var tables = new Dictionary<string,string> {
            ["__EFMigrationsHistory"]="MigrationId", ["AspNetUsers"]="Id", ["Patients"]="PatientId",
            ["Doctors"]="DoctorId", ["Appointments"]="AppointmentId", ["BookingRecords"]="AppointmentId",
            ["AppointmentChanges"]="AppointmentId,Version", ["BookingEvents"]="AppointmentId,Version",
            ["DoctorLeaves"]="Id", ["LeaveDecisions"]="LeaveId,Version", ["LeaveContacts"]="AppointmentId",
            ["ContactAttempts"]="AppointmentId,Version"
        };
        var signatures = new List<string>();
        foreach (var (table, order) in tables)
        {
            // Only fixed identifiers from the table above enter this query. No row contents leave SQL.
            var sql = $"SELECT CONVERT(varchar(64), HASHBYTES('SHA2_256', (SELECT * FROM [{table}] ORDER BY {order} FOR JSON PATH, INCLUDE_NULL_VALUES)), 2) AS Value";
            signatures.Add(await db.Database.SqlQueryRaw<string>(sql).SingleAsync());
        }
        return signatures;
    }

    [Fact]
    public async Task LeaveTransitionsEnforceRoleStateAndNoSelfApproval()
    {
        using var patient = await Patient();
        using var doctor = clinic.OpenClient();
        using var stranger = clinic.OpenClient();
        using var manager = clinic.OpenClient();
        await Login(manager, ClinicFixture.ManagerEmail);
        var initial = await Offering(patient);
        var other = await Offering(patient);
        await AuthorizeLeaveDoctor(stranger, other.DoctorId);
        var leave = await RequestLeave(doctor, initial.DoctorId);
        var path = "/api/leave/" + leave.Id;

        var pendingAvailability = await patient.GetStringAsync(
            $"/api/Availability/doctor/{initial.DoctorId}?date={Date:yyyy-MM-dd}&typeId=1"
        );
        Assert.Contains(initial.StartUtc.ToString("O")[..16], pendingAvailability);
        Assert.DoesNotContain("Private absence", pendingAvailability);

        Assert.Equal(
            HttpStatusCode.NotFound,
            (await stranger.GetAsync(path + "/history")).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Conflict,
            (
                await manager.PostAsJsonAsync(
                    path + "/withdraw",
                    new LeaveDecision(1, "manager cannot withdraw pending")
                )
            ).StatusCode
        );
        (
            await manager.PostAsJsonAsync(
                path + "/approve",
                await Acknowledge(manager, leave.Id)
            )
        ).EnsureSuccessStatusCode();
        Assert.Equal(
            HttpStatusCode.Conflict,
            (
                await doctor.PostAsJsonAsync(
                    path + "/withdraw",
                    new LeaveDecision(2, "doctor cannot withdraw approved")
                )
            ).StatusCode
        );

        var self = await doctor.PostAsJsonAsync(
            "/api/leave",
            new SubmitLeave(Date.AddHours(14), Date.AddHours(15), "self-approval check")
        );
        self.EnsureSuccessStatusCode();
        var selfLeave = (await self.Content.ReadFromJsonAsync<LeaveView>())!;

        await using var db = clinic.OpenContext();
        var managerId = await db
            .Users.Where(u => u.Email == ClinicFixture.ManagerEmail)
            .Select(u => u.Id)
            .SingleAsync();
        var doctorUserId = await db
            .Doctors.Where(d => d.DoctorId == initial.DoctorId)
            .Select(d => d.UserId!)
            .SingleAsync();
        await db
            .Doctors.Where(d => d.DoctorId == initial.DoctorId)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.UserId, managerId));
        try
        {
            Assert.Equal(
                HttpStatusCode.Conflict,
                (
                    await manager.PostAsJsonAsync(
                        $"/api/leave/{selfLeave.Id}/approve",
                        await Acknowledge(manager, selfLeave.Id)
                    )
                ).StatusCode
            );
            Assert.Equal(
                HttpStatusCode.Conflict,
                (
                    await manager.PostAsJsonAsync(
                        $"/api/leave/{selfLeave.Id}/reject",
                        new LeaveDecision(1, "self reject blocked")
                    )
                ).StatusCode
            );
        }
        finally
        {
            await db
                .Doctors.Where(d => d.DoctorId == initial.DoctorId)
                .ExecuteUpdateAsync(s => s.SetProperty(d => d.UserId, doctorUserId));
        }
    }
}
