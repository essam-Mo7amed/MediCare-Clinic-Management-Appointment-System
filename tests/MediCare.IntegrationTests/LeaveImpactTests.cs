using System.Net;
using System.Net.Http.Json;
using DepiProject.Model;
using MediCare.Data.Booking;
using MediCare.Data.Operations;
using MediCare.Services.Booking;
using MediCare.Services.Operations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MediCare.IntegrationTests;

public sealed partial class LeaveTests(ClinicFixture fixture) : BookingTestBase(fixture), IClassFixture<ClinicFixture>
{
    [Fact]
    public async Task ManagerMustReviewCurrentImpactAndWithdrawalPreservesClinicCancellation()
    {
        using var patient = await Patient();
        using var doctor = clinic.OpenClient();
        using var manager = clinic.OpenClient();
        var initial = await Offering(patient);
        await AuthorizeLeaveDoctor(doctor, initial.DoctorId);
        await using var db = clinic.OpenContext();
        await Login(manager, ClinicFixture.ManagerEmail);
        var receipt = await Read(await patient.PostAsJsonAsync(Route, initial));
        var start = Date.AddHours(9);
        var submitted = await doctor.PostAsJsonAsync(
            "/api/leave",
            new SubmitLeave(start, start.AddHours(1), "private test reason")
        );
        submitted.EnsureSuccessStatusCode();
        var leave = (await submitted.Content.ReadFromJsonAsync<LeaveView>())!;
        var path = "/api/leave/" + leave.Id;
        var preview = (await manager.GetFromJsonAsync<LeaveImpact>(path + "/impact"))!;
        Assert.Equal(receipt.Reference, Assert.Single(preview.Appointments).Reference);
        var next = await Read(
            await patient.PostAsJsonAsync(
                Route,
                initial with
                {
                    StartUtc = receipt.EndUtc,
                    IdempotencyKey = Guid.NewGuid(),
                }
            )
        );
        var adjacent = await Read(
            await patient.PostAsJsonAsync(
                Route,
                initial with
                {
                    StartUtc = next.EndUtc,
                    IdempotencyKey = Guid.NewGuid(),
                }
            )
        );
        var approve = new LeaveDecision(1, "reviewed", preview.Revision, true);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await doctor.PostAsJsonAsync(path + "/approve", approve)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Conflict,
            (await manager.PostAsJsonAsync(path + "/approve", approve)).StatusCode
        );
        preview = (await manager.GetFromJsonAsync<LeaveImpact>(path + "/impact"))!;
        Assert.Equal(2, preview.Count);
        (
            await manager.PostAsJsonAsync(
                path + "/approve",
                approve with
                {
                    ImpactRevision = preview.Revision,
                }
            )
        ).EnsureSuccessStatusCode();
        Assert.Equal(2, await db.Set<LeaveContact>().CountAsync(x => x.LeaveId == leave.Id));
        Assert.Equal(
            2,
            await db.Set<BookingEvent>()
                .CountAsync(x => x.DoctorId == initial.DoctorId && x.Kind == "ClinicCancelled")
        );
        Assert.Equal(
            adjacent,
            await patient.GetFromJsonAsync<Receipt>(Route + "/" + adjacent.Reference)
        );
        var cancelled = (await patient.GetFromJsonAsync<Receipt>(Route + "/" + receipt.Reference))!;
        Assert.Equal(receipt with { Status = "Cancelled", Version = 2 }, cancelled);
        Assert.Equal(
            HttpStatusCode.Conflict,
            (
                await patient.PostAsJsonAsync(
                    Route,
                    initial with
                    {
                        IdempotencyKey = Guid.NewGuid(),
                    }
                )
            ).StatusCode
        );
        (
            await manager.PostAsJsonAsync(
                path + "/withdraw",
                new LeaveDecision(2, "schedule restored")
            )
        ).EnsureSuccessStatusCode();
        Assert.Equal(
            cancelled,
            await patient.GetFromJsonAsync<Receipt>(Route + "/" + receipt.Reference)
        );
        Assert.Equal(2, await db.Set<LeaveContact>().CountAsync(x => x.LeaveId == leave.Id));
        (
            await patient.PostAsJsonAsync(Route, initial with { IdempotencyKey = Guid.NewGuid() })
        ).EnsureSuccessStatusCode();
    }

    private async Task AuthorizeLeaveDoctor(HttpClient doctor, int doctorId)
    {
        var email = Guid.NewGuid().ToString("N") + "@leave.invalid";
        await using var db = clinic.OpenContext();
        var accountId = await db
            .Doctors.Where(d => d.DoctorId == doctorId)
            .Select(d => d.UserId)
            .SingleAsync();
        using (var scope = clinic.OpenScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            var u = (await users.FindByIdAsync(accountId))!;
            u.Email = email;
            u.UserName = email;
            Assert.True((await users.UpdateAsync(u)).Succeeded);
            Assert.True((await users.AddPasswordAsync(u, clinic.Password)).Succeeded);
            Assert.True((await users.AddToRoleAsync(u, "Doctor")).Succeeded);
        }
        await Login(doctor, email);
    }
}
