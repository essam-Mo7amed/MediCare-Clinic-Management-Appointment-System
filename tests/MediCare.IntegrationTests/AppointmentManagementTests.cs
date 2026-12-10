using System.Net;
using System.Net.Http.Json;
using MediCare.Data.Booking;
using MediCare.Services.Booking;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MediCare.IntegrationTests;

public sealed partial class BookingTests
{
    [Fact]
    public async Task OwnerCanMoveThenCancelAndReplayAllCommittedVersions()
    {
        using var client = await Patient();
        using var stranger = await Patient();
        var initial = await Offering(client);
        var first = await Read(await client.PostAsJsonAsync(Route, initial));
        var upcoming = await client.GetFromJsonAsync<AppointmentPage>(
            "/api/appointments/mine?view=upcoming"
        );
        Assert.True(Assert.Single(upcoming!.Items).CanChange);
        Assert.Empty(
            (await stranger.GetFromJsonAsync<AppointmentPage>("/api/appointments/mine"))!.Items
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await client.GetAsync("/api/appointments/operations")).StatusCode
        );
        using var manager = clinic.OpenClient();
        await Login(manager, ClinicFixture.ManagerEmail);
        var ops = await manager.GetFromJsonAsync<AppointmentPage>(
            "/api/appointments/operations?doctorId=" + first.DoctorId
        );
        Assert.False(Assert.Single(ops!.Items).CanChange);
        var move = Move(first, initial, 5);
        var path = Changes(first, "reschedule");
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await stranger.PostAsJsonAsync(path, move)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Conflict,
            (await client.PostAsJsonAsync(path, move with { TermsVersion = "stale" })).StatusCode
        );
        var pair = await Task.WhenAll(
            client.PostAsJsonAsync(path, move),
            client.PostAsJsonAsync(path, move)
        );
        var moved = await Read(pair[0]);
        Assert.Equal(moved, await Read(pair[1]));
        Assert.Equal(first.Reference, moved.Reference);
        Assert.Equal(2, moved.Version);
        Assert.Equal(move.StartUtc, moved.StartUtc);
        Assert.Equal(
            HttpStatusCode.Conflict,
            (
                await client.PostAsJsonAsync(path, move with { IdempotencyKey = Guid.NewGuid() })
            ).StatusCode
        );
        var cancel = new ChangeRequest(2, Guid.NewGuid(), "patient request");
        var cancelled = await Read(await client.PostAsJsonAsync(Changes(first, "cancel"), cancel));
        Assert.Equal("Cancelled", cancelled.Status);
        Assert.Equal(3, cancelled.Version);
        Assert.Equal(
            cancelled,
            await Read(await client.PostAsJsonAsync(Changes(first, "cancel"), cancel))
        );
        Assert.Equal(moved, await Read(await client.PostAsJsonAsync(path, move)));
        Assert.Equal(first, await Read(await client.PostAsJsonAsync(Route, initial)));
        Assert.Equal(
            HttpStatusCode.Conflict,
            (
                await client.PostAsJsonAsync(
                    path,
                    move with
                    {
                        ExpectedVersion = 3,
                        IdempotencyKey = Guid.NewGuid(),
                    }
                )
            ).StatusCode
        );
        Assert.Empty(
            (
                await client.GetFromJsonAsync<AppointmentPage>(
                    "/api/appointments/mine?view=upcoming"
                )
            )!.Items
        );
        Assert.False(
            Assert
                .Single(
                    (
                        await client.GetFromJsonAsync<AppointmentPage>(
                            "/api/appointments/mine?view=history"
                        )
                    )!.Items
                )
                .CanChange
        );
        var history = await client.GetFromJsonAsync<ChangeEntry[]>(Changes(first, "history"));
        Assert.Equal(first, history![0].Before);
        Assert.Equal(moved, history[0].After);
        Assert.Equal(cancelled, history[1].After);
        await using var db = clinic.OpenContext();
        Assert.Equal(3, await db.Set<BookingEvent>().CountAsync(x => x.DoctorId == first.DoctorId));
        Assert.Equal(1, await db.Appointments.CountAsync(x => x.DoctorId == first.DoctorId));
        (
            await stranger.PostAsJsonAsync(Route, initial with { StartUtc = moved.StartUtc })
        ).EnsureSuccessStatusCode();
    }

    [Theory]
    [InlineData("cancel")]
    [InlineData("reschedule")]
    [InlineData("book")]
    public async Task ConcurrentChangesHaveExactlyOneWinner(string competitor)
    {
        using var client = await Patient();
        using var other = await Patient();
        var initial = await Offering(client);
        var first = await Read(await client.PostAsJsonAsync(Route, initial));
        var move = Move(first, initial, 60);
        var movePath = Changes(first, "reschedule");
        var firstRequest = client.PostAsJsonAsync(movePath, move);
        var secondRequest = competitor switch
        {
            "book" => other.PostAsJsonAsync(
                Route,
                initial with
                {
                    StartUtc = first.StartUtc.AddMinutes(65),
                }
            ),
            "reschedule" => client.PostAsJsonAsync(movePath, Move(first, initial, 90)),
            _ => client.PostAsJsonAsync(
                Changes(first, "cancel"),
                new ChangeRequest(1, Guid.NewGuid(), null)
            ),
        };
        var results = await Task.WhenAll(firstRequest, secondRequest);
        Assert.Single(results, x => x.IsSuccessStatusCode);
        Assert.Single(results, x => x.StatusCode == HttpStatusCode.Conflict);
        await using var db = clinic.OpenContext();
        var b = await db.Set<BookingRecord>()
            .Include(x => x.Appointment)
            .SingleAsync(x => x.Reference == first.Reference);
        var unchanged = competitor == "book" && !results[0].IsSuccessStatusCode;
        Assert.Equal(unchanged ? 1 : 2, b.Version);
        Assert.Equal(
            b.Version - 1,
            await db.Set<AppointmentChange>().CountAsync(x => x.AppointmentId == b.AppointmentId)
        );
        Assert.Equal(
            b.Version,
            await db.Set<BookingEvent>().CountAsync(x => x.AppointmentId == b.AppointmentId)
        );
        if (unchanged)
            Assert.Equal(first.StartUtc, b.Appointment.StartUtc);
    }

    [Fact]
    public async Task FailedRescheduleRetainsOriginalTermsCapacityAndEvents()
    {
        using var client = await Patient();
        var initial = await Offering(client);
        var first = await Read(await client.PostAsJsonAsync(Route, initial));
        var other = await Offering(client);
        await Read(await client.PostAsJsonAsync(Route, other with { StartUtc = first.EndUtc }));
        var move = Move(first, initial, 30);
        Assert.Equal(
            HttpStatusCode.Conflict,
            (await client.PostAsJsonAsync(Changes(first, "reschedule"), move)).StatusCode
        );
        move = Move(first, initial, 60);
        await using var db = clinic.OpenContext();
        var actor = await db.Set<BookingRecord>()
            .Where(b => b.Reference == first.Reference)
            .Select(b => b.ActorId)
            .SingleAsync();
        await db.Database.ExecuteSqlRawAsync(
            "ALTER TABLE BookingEvents WITH NOCHECK ADD CONSTRAINT CK_TestMoveFailure CHECK (Kind <> 'PatientRescheduled')"
        );
        try
        {
            using var scope = clinic.OpenScope();
            await Assert.ThrowsAsync<DbUpdateException>(() =>
                scope
                    .ServiceProvider.GetRequiredService<AppointmentManagement>()
                    .Change(actor, first.Reference, true, move, default)
            );
        }
        finally
        {
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE BookingEvents DROP CONSTRAINT CK_TestMoveFailure"
            );
        }
        Assert.Equal(first, await client.GetFromJsonAsync<Receipt>(Route + "/" + first.Reference));
        Assert.Empty((await client.GetFromJsonAsync<ChangeEntry[]>(Changes(first, "history")))!);
        Assert.Equal(1, await db.Set<BookingEvent>().CountAsync(x => x.DoctorId == first.DoctorId));
        Assert.Equal(
            2,
            (await Read(await client.PostAsJsonAsync(Changes(first, "reschedule"), move))).Version
        );
    }
}
