using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DepiProject.Model;
using DepiProject.Model.Enums;
using MediCare.Services.Booking;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MediCare.IntegrationTests;

public sealed partial class BookingTests
{
    [Theory]
    [InlineData(0, HttpStatusCode.OK)]
    [InlineData(1, HttpStatusCode.Conflict)]
    public async Task PatientCancellationEnforcesSavedDeadlineOverHttp(
        int ticks,
        HttpStatusCode expected
    )
    {
        using var patient = await Patient();
        var receipt = await Read(await patient.PostAsJsonAsync(Route, await Offering(patient)));
        clinic.Clock.FixedUtc = receipt
            .StartUtc.AddHours(-receipt.Policy.CancellationHours)
            .AddTicks(ticks);
        try
        {
            var response = await patient.PostAsJsonAsync(
                Changes(receipt, "cancel"),
                new ChangeRequest(1, Guid.NewGuid(), null)
            );
            Assert.Equal(expected, response.StatusCode);
            var current = await patient.GetFromJsonAsync<Receipt>(Route + "/" + receipt.Reference);
            Assert.Equal(ticks == 0 ? "Cancelled" : "Confirmed", current!.Status);
        }
        finally
        {
            clinic.Clock.FixedUtc = null;
        }
    }

    [Fact]
    public async Task AssignedAndOperationalListsScopePageAndFilterLegacyRecords()
    {
        using var manager = clinic.OpenClient();
        await Login(manager, ClinicFixture.ManagerEmail);
        using var patient = await Patient();
        var other = await Offering(patient);
        var modern = await Read(await patient.PostAsJsonAsync(Route, other));
        await using var db = clinic.OpenContext();
        var specialty = await db
            .Doctors.Where(d => d.DoctorId == other.DoctorId)
            .Select(d => d.SpecializationId)
            .SingleAsync();
        var email = Guid.NewGuid().ToString("N") + "@assigned.invalid";
        using var doctor = clinic.OpenClient();
        var application = await doctor.PostAsJsonAsync(
            "/api/Auth/apply-doctor",
            new
            {
                email,
                displayName = "Assigned clinician",
                city = "Cairo",
                specializationId = specialty,
                phoneNumber = "01234567890",
                clinic.Password,
                confirmPassword = clinic.Password,
            }
        );
        application.EnsureSuccessStatusCode();
        var id = (await application.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("doctorId")
            .GetInt32();
        (
            await manager.PutAsJsonAsync(
                $"/api/Manager/doctor-applications/{id}/decision",
                new { isApproved = true }
            )
        ).EnsureSuccessStatusCode();
        await Login(doctor, email);
        var local = Date.AddHours(14);
        for (var i = 0; i < 51; i++)
            db.Appointments.Add(
                new Appointment
                {
                    PatientId = modern.PatientId,
                    DoctorId = id,
                    StartDateTime = local.AddMinutes(i),
                    EndDateTime = local.AddMinutes(i + 1),
                    Status = AppointmentStatus.Completed,
                }
            );
        await db.SaveChangesAsync();
        var path = "/api/appointments/assigned?view=history";
        var first = await doctor.GetFromJsonAsync<AppointmentPage>(path);
        Assert.Equal(50, first!.Items.Count);
        Assert.True(first.HasMore);
        Assert.All(
            first.Items,
            x =>
            {
                Assert.Equal("Assigned clinician", x.Doctor);
                Assert.Null(x.Fee);
                Assert.Null(x.Reference);
                Assert.Null(x.StartUtc);
                Assert.False(x.CanChange);
            }
        );
        var second = await doctor.GetFromJsonAsync<AppointmentPage>(path + "&page=2");
        Assert.False(second!.HasMore);
        Assert.DoesNotContain(Assert.Single(second.Items).Id, first.Items.Select(x => x.Id));
        var foreign = await doctor.GetFromJsonAsync<AppointmentPage>(
            "/api/appointments/assigned?doctorId=" + other.DoctorId
        );
        Assert.Empty(foreign!.Items);
        var tomorrow = DateTimeOffset.UtcNow.AddDays(1).ToString("O");
        Assert.Empty(
            (
                await doctor.GetFromJsonAsync<AppointmentPage>(
                    path + "&until=" + Uri.EscapeDataString(tomorrow)
                )
            )!.Items
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await doctor.GetAsync("/api/appointments/operations")).StatusCode
        );
        using var reception = clinic.OpenClient();
        var staff = Guid.NewGuid().ToString("N") + "@desk.invalid";
        (
            await manager.PostAsJsonAsync(
                "/api/Manager/create-receptionist",
                new
                {
                    fullName = "Local Desk",
                    email = staff,
                    clinic.Password,
                }
            )
        ).EnsureSuccessStatusCode();
        await Login(reception, staff);
        var route = "/api/appointments/operations?status=Confirmed&doctorId=" + other.DoctorId;
        var row = Assert.Single((await reception.GetFromJsonAsync<AppointmentPage>(route))!.Items);
        Assert.Equal(modern.Reference, row.Reference);
        Assert.False(row.CanChange);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await reception.PostAsJsonAsync(
                    Changes(modern, "cancel"),
                    new ChangeRequest(1, Guid.NewGuid(), null)
                )
            ).StatusCode
        );
    }
}
