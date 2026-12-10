using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DepiProject.Model;
using DepiProject.Model.Enums;
using MediCare.Data.Booking;
using MediCare.Data.Scheduling;
using MediCare.Services.Booking;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MediCare.IntegrationTests;

public sealed partial class BookingTests(ClinicFixture fixture) : BookingTestBase(fixture), IClassFixture<ClinicFixture>
{
    [Theory]
    [InlineData("duplicate")]
    [InlineData("doctor")]
    [InlineData("patient")]
    public async Task CompetingRequestsCommitExactlyOneBooking(string race)
    {
        using var first = await Patient();
        using var other = await Patient();
        var a = await Offering(first);
        var b = race switch
        {
            "doctor" => a with
            {
                StartUtc = a.StartUtc.AddMinutes(5),
                IdempotencyKey = Guid.NewGuid(),
            },
            "patient" => (await Offering(first)) with { StartUtc = a.StartUtc.AddMinutes(5) },
            _ => a with { Notes = "test notes" },
        };
        var responses = await Task.WhenAll(
            first.PostAsJsonAsync(Route, a),
            (race == "doctor" ? other : first).PostAsJsonAsync(Route, b)
        );
        Assert.Equal(
            race == "duplicate" ? 2 : 1,
            responses.Count(x => x.StatusCode == HttpStatusCode.OK)
        );
        Assert.All(
            responses.Where(x => !x.IsSuccessStatusCode),
            x => Assert.Equal(HttpStatusCode.Conflict, x.StatusCode)
        );
        var winner = (
            await responses.First(x => x.IsSuccessStatusCode).Content.ReadFromJsonAsync<Receipt>()
        )!;
        Assert.NotEqual(Guid.Empty, winner.Reference);
        if (race == "duplicate")
            Assert.Equal(winner, await responses[1].Content.ReadFromJsonAsync<Receipt>());
        await using var db = clinic.OpenContext();
        var saved = await db.Set<BookingRecord>()
            .Include(x => x.Appointment)
            .SingleAsync(x => x.DoctorId == a.DoctorId || x.DoctorId == b.DoctorId);
        Assert.Equal(winner.Reference, saved.Reference);
        Assert.Equal(123.45m, saved.Fee);
        Assert.Equal("EGP", saved.Currency);
        Assert.Equal("test notes", saved.Appointment.Notes);
        Assert.Equal(AppointmentStatus.Confirmed, saved.Appointment.Status);
        Assert.Equal(
            TimeSpan.FromMinutes(30),
            saved.Appointment.EndUtc - saved.Appointment.StartUtc
        );
        var ev = await db.Set<BookingEvent>()
            .SingleAsync(x => x.AppointmentId == saved.AppointmentId);
        Assert.Equal(
            (saved.Version, saved.DoctorId, saved.Appointment.PatientId),
            (ev.Version, ev.DoctorId, ev.PatientId)
        );
        Assert.Equal(
            1,
            await db.Appointments.CountAsync(x =>
                x.DoctorId == a.DoctorId || x.DoctorId == b.DoctorId
            )
        );
        if (race == "duplicate")
        {
            Assert.Equal(
                winner,
                await first.GetFromJsonAsync<Receipt>(Route + "/" + winner.Reference)
            );
            Assert.Equal(
                HttpStatusCode.NotFound,
                (await other.GetAsync(Route + "/" + winner.Reference)).StatusCode
            );
            Assert.Equal(
                HttpStatusCode.Conflict,
                (await first.PostAsJsonAsync(Route, a with { Notes = "different" })).StatusCode
            );
            var adjacent = await first.PostAsJsonAsync(
                Route,
                a with
                {
                    StartUtc = winner.EndUtc,
                    IdempotencyKey = Guid.NewGuid(),
                }
            );
            adjacent.EnsureSuccessStatusCode();
            Assert.NotEqual(
                winner.Reference,
                (await adjacent.Content.ReadFromJsonAsync<Receipt>())!.Reference
            );
        }
    }

    [Fact]
    public async Task BookingAndOfferingChangeUseOneDoctorLock()
    {
        using var patient = await Patient();
        using var manager = clinic.OpenClient();
        await Login(manager, ClinicFixture.ManagerEmail);
        var request = await Offering(patient);
        var race = await Task.WhenAll(
            patient.PostAsJsonAsync(Route, request),
            manager.PutAsJsonAsync(
                $"/api/scheduling/doctor/{request.DoctorId}/offerings/1",
                new
                {
                    durationMinutes = 45,
                    fee = 555,
                    active = true,
                }
            )
        );
        Assert.Single(race, x => x.IsSuccessStatusCode);
        Assert.Single(race, x => x.StatusCode == HttpStatusCode.Conflict);
        await using var db = clinic.OpenContext();
        var count = await db.Appointments.CountAsync(x => x.DoctorId == request.DoctorId);
        Assert.Equal(race[0].IsSuccessStatusCode ? 1 : 0, count);
        Assert.Equal(
            count,
            await db.Set<BookingEvent>().CountAsync(x => x.DoctorId == request.DoctorId)
        );
        Assert.Equal(
            count == 1 ? 123.45m : 555m,
            (await db.Set<DoctorOffering>().FindAsync(request.DoctorId, 1))!.Fee
        );
    }

    [Fact]
    public async Task CurrentEligibilityTermsAndFullIntervalAreRequired()
    {
        using var client = await Patient();
        var request = await Offering(client);
        using var guest = clinic.OpenClient();
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await guest.PostAsJsonAsync(Route, request)).StatusCode
        );
        await Login(guest, ClinicFixture.ManagerEmail);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await guest.PostAsJsonAsync(Route, request)).StatusCode
        );
        var followup = await Offering(client, 2);
        foreach (
            var invalid in new[]
            {
                request with
                {
                    TermsVersion = "expired",
                },
                request with
                {
                    DoctorId = int.MaxValue,
                },
                request with
                {
                    TypeId = 33,
                },
                request with
                {
                    StartUtc = request.StartUtc.AddMinutes(1),
                },
                request with
                {
                    StartUtc = request.StartUtc.AddDays(-14),
                },
                request with
                {
                    StartUtc = request.StartUtc.AddDays(35),
                },
                followup,
            }
        )
            Assert.Equal(
                HttpStatusCode.Conflict,
                (await client.PostAsJsonAsync(Route, invalid)).StatusCode
            );
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PostAsJsonAsync(Route, request with { Consent = false })).StatusCode
        );
        await using var db = clinic.OpenContext();
        var offer = (await db.Set<DoctorOffering>().FindAsync(request.DoctorId, 1))!;
        offer.Active = false;
        await db.SaveChangesAsync();
        async Task Conflict() =>
            Assert.Equal(
                HttpStatusCode.Conflict,
                (await client.PostAsJsonAsync(Route, request)).StatusCode
            );
        await Conflict();
        offer.Active = true;
        var doctor = (await db.Doctors.FindAsync(request.DoctorId))!;
        doctor.IsActive = false;
        await db.SaveChangesAsync();
        await Conflict();
        doctor.IsActive = true;
        var pause = new DoctorBreak
        {
            DoctorId = request.DoctorId,
            DayOfWeek = Date.DayOfWeek,
            StartTime = TimeSpan.FromHours(9.25),
            EndTime = TimeSpan.FromHours(10),
        };
        db.Add(pause);
        await db.SaveChangesAsync();
        await Conflict();
        db.Remove(pause);
        db.DoctorVacations.Add(
            new DoctorVacation
            {
                DoctorId = request.DoctorId,
                StartDate = Date,
                EndDate = Date,
            }
        );
        await db.SaveChangesAsync();
        await Conflict();
        Assert.False(
            await db.Appointments.AnyAsync(x =>
                x.DoctorId == request.DoctorId || x.DoctorId == followup.DoctorId
            )
        );
    }

    [Fact]
    public async Task BusyDoctorReturnsRetryableFailureAndDoesNotConsumeKey()
    {
        using var client = await Patient();
        var request = await Offering(client);
        await using var db = clinic.OpenContext();
        await using (var holding = await db.Database.BeginTransactionAsync())
        {
            Assert.True(await new ScheduleRepository(db).LockDoctor(request.DoctorId, default));
            using var response = await client.PostAsJsonAsync(Route, request);
            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
            Assert.False(await db.Appointments.AnyAsync(x => x.DoctorId == request.DoctorId));
            await holding.RollbackAsync();
        }
        (await client.PostAsJsonAsync(Route, request)).EnsureSuccessStatusCode();
        Assert.Equal(
            1,
            await db.Set<BookingEvent>().CountAsync(x => x.DoctorId == request.DoctorId)
        );
    }

    [Fact]
    public async Task RejectsPatientImpersonationAndInactiveProfiles()
    {
        using var client = await Patient();
        var request = await Offering(client);
        using var spoof = await client.PostAsJsonAsync(
            Route,
            new
            {
                request.DoctorId,
                request.TypeId,
                request.StartUtc,
                request.TermsVersion,
                request.IdempotencyKey,
                request.Consent,
                patientId = 1,
            }
        );
        Assert.Equal(HttpStatusCode.BadRequest, spoof.StatusCode);
        await using var db = clinic.OpenContext();
        var patient = await db.Patients.OrderByDescending(x => x.PatientId).FirstAsync();
        patient.IsActive = false;
        await db.SaveChangesAsync();
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync(Route, request)).StatusCode
        );
        Assert.False(await db.Appointments.AnyAsync(x => x.DoctorId == request.DoctorId));
    }

    [Fact]
    public async Task FailedEventInsertRollsBackAndKeyCanBeRetried()
    {
        using var client = await Patient();
        var request = await Offering(client);
        await using var db = clinic.OpenContext();
        var actor = await db
            .Patients.OrderByDescending(x => x.PatientId)
            .Select(x => x.UserId)
            .FirstAsync();
        await db.Database.ExecuteSqlRawAsync(
            "ALTER TABLE BookingEvents WITH NOCHECK ADD CONSTRAINT CK_TestEventFailure CHECK (Kind <> 'AppointmentBooked')"
        );
        try
        {
            using var scope = clinic.OpenScope();
            var service = scope.ServiceProvider.GetRequiredService<BookingService>();
            await Assert.ThrowsAsync<DbUpdateException>(() =>
                service.Book(actor!, request, default)
            );
            Assert.False(await db.Appointments.AnyAsync(x => x.DoctorId == request.DoctorId));
            Assert.False(
                await db.Set<BookingEvent>().AnyAsync(x => x.DoctorId == request.DoctorId)
            );
        }
        finally
        {
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE BookingEvents DROP CONSTRAINT CK_TestEventFailure"
            );
        }
        (await client.PostAsJsonAsync(Route, request)).EnsureSuccessStatusCode();
        Assert.Equal(
            1,
            await db.Set<BookingRecord>()
                .CountAsync(x => x.IdempotencyKey == request.IdempotencyKey)
        );
    }
}
