using Microsoft.AspNetCore.Identity;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DepiProject.Model;
using DepiProject.Model.Enums;
using MediCare.Data.Booking;
using MediCare.Services.Operations;
using MediCare.Data.Scheduling;
using MediCare.Services.Booking;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MediCare.IntegrationTests;

public abstract class BookingTestBase(ClinicFixture fixture)
{
    protected ClinicFixture clinic { get; } = fixture;
    protected const string Route = "/api/bookings";
    protected static readonly DateTime Date = DateTime.SpecifyKind(
        DateTime.UtcNow.Date.AddDays(7),
        DateTimeKind.Unspecified
    );

    protected const string Profiles = "/api/desk/patients";

    protected async Task<HttpClient> Desk()
    {
        using var manager = clinic.OpenClient();
        await Login(manager, ClinicFixture.ManagerEmail);
        var email = Guid.NewGuid().ToString("N") + "@desk.invalid";
        (
            await manager.PostAsJsonAsync(
                "/api/Manager/create-receptionist",
                new
                {
                    email,
                    fullName = "Desk staff",
                    clinic.Password,
                }
            )
        ).EnsureSuccessStatusCode();
        var desk = clinic.OpenClient();
        await Login(desk, email);
        return desk;
    }

    protected static Task<HttpResponseMessage> Act(
        HttpClient client,
        Receipt r,
        string operation,
        int version,
        string? reason = null
    ) =>
        client.PostAsJsonAsync(
            $"/api/desk/visits/{r.Reference}/{operation}",
            new AttendanceInput(version, reason)
        );

    protected async Task Login(HttpClient client, string email)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/Auth/login",
            new { email, clinic.Password }
        );
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            login.GetProperty("token").GetString()
        );
    }

    protected async Task<HttpClient> Patient()
    {
        var client = clinic.OpenClient();
        var email = Guid.NewGuid().ToString("N") + "@booking.invalid";
        using var response = await client.PostAsJsonAsync(
            "/api/Auth/register-patient",
            new
            {
                email,
                fullName = "Booking Patient",
                phoneNumber = "01234567890",
                clinic.Password,
                confirmPassword = clinic.Password,
            }
        );
        response.EnsureSuccessStatusCode();
        await Login(client, email);
        return client;
    }

    protected async Task<BookingRequest> Offering(HttpClient client, int type = 1)
    {
        await using var db = clinic.OpenContext();
        var doctor = new Doctor
        {
            DisplayName = "Booking Doctor",
            Specialization = new Specialization { Name = Guid.NewGuid().ToString("N") },
            User = new User { FullName = "Booking Doctor" },
            ApprovalStatus = DoctorApprovalStatus.Approved,
        };
        db.WorkingHours.Add(
            new WorkingHour
            {
                Doctor = doctor,
                DayOfWeek = Date.DayOfWeek,
                StartTime = TimeSpan.FromHours(9),
                EndTime = TimeSpan.FromHours(12),
            }
        );
        db.Add(
            new DoctorOffering
            {
                Doctor = doctor,
                TypeId = type,
                DurationMinutes = 30,
                Fee = 123.45m,
                Currency = "EGP",
                Active = true,
            }
        );
        await db.SaveChangesAsync();
        var terms = await client.GetFromJsonAsync<JsonElement>(
            $"/api/scheduling/doctor/{doctor.DoctorId}/terms"
        );
        var version = terms.GetProperty("offerings")[0].GetProperty("termsVersion").GetString()!;
        var utc = TimeZoneInfo.ConvertTimeToUtc(
            Date.AddHours(9),
            TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo")
        );
        return new(doctor.DoctorId, type, utc, version, Guid.NewGuid(), true, "  test notes ");
    }

    protected static string Changes(Receipt receipt, string operation) =>
        $"/api/appointments/{receipt.Reference}/{operation}";

    protected static ChangeRequest Move(Receipt receipt, BookingRequest initial, int minutes) =>
        new(
            receipt.Version,
            Guid.NewGuid(),
            null,
            receipt.StartUtc.AddMinutes(minutes),
            initial.TermsVersion,
            true
        );

    protected static async Task<Receipt> Read(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Receipt>())!;
    }
    protected async Task AuthorizeLeaveDoctor(HttpClient doctor, int doctorId)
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
