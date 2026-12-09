using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DepiProject.Data;
using DepiProject.Model;
using DepiProject.Model.Enums;
using MediCare.Services.Directory;
using MediCare.Services.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MediCare.IntegrationTests;

public class DoctorDirectoryTests(ClinicFixture clinic) : IClassFixture<ClinicFixture>
{
    private static Doctor Doctor(string name, Specialization specialty) => new()
    {
        DisplayName = name, City = "East Tanta", Specialization = specialty,
        User = new User { FullName = name, Email = name + "@directory.invalid" },
        ApprovalStatus = DoctorApprovalStatus.Approved
    };

    [Fact]
    public async Task AnonymousDirectoryProjectsPublicFieldsAndFiltersInSql()
    {
        using var http = clinic.OpenClient();
        await using var db = clinic.OpenContext();
        var specialty = new Specialization { Name = "Directory specialty" };
        var visible = Doctor("Needle", specialty);
        var pending = Doctor("Pending", specialty);
        pending.ApprovalStatus = DoctorApprovalStatus.Pending;
        var inactive = Doctor("Inactive", specialty);
        inactive.IsActive = false;
        var disabled = Doctor("Disabled", specialty);
        disabled.User.IsActive = false;
        var retired = Doctor("Retired", new Specialization { Name = "Retired specialty", IsActive = false });
        var other = Doctor("Different", new Specialization { Name = "Other specialty" });
        other.City = "West";
        db.AddRange(visible, pending, inactive, disabled, retired, other);
        await db.SaveChangesAsync();

        var detail = await http.GetFromJsonAsync<JsonElement>($"/api/Doctors/{visible.DoctorId}");
        var expected = JsonSerializer.SerializeToElement(new { doctorId = visible.DoctorId, displayName = "Needle",
            specializationName = specialty.Name,
            city = "East Tanta", profileImageKey = (string?)null });
        Assert.True(JsonElement.DeepEquals(expected, detail));
        var list = await http.GetFromJsonAsync<JsonElement[]>("/api/Doctors");
        Assert.Contains(list!, item => JsonElement.DeepEquals(item, expected));
        foreach (var hidden in new[] { pending, inactive, disabled, retired })
        {
            Assert.DoesNotContain(list!, item => item.GetProperty("doctorId").GetInt32() == hidden.DoctorId);
            using var response = await http.GetAsync($"/api/Doctors/{hidden.DoctorId}");
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal("Doctor not found.", await response.Content.ReadAsStringAsync());
        }
        foreach (var filter in new[] { "search?name=%20eed%20", "by-city?city=%20Tan%20",
            $"by-specialization/{specialty.SpecializationId}" })
        {
            var rows = await http.GetFromJsonAsync<JsonElement[]>("/api/Doctors/" + filter);
            Assert.True(JsonElement.DeepEquals(expected, Assert.Single(rows!)));
        }
        Assert.Empty((await http.GetFromJsonAsync<JsonElement[]>("/api/Doctors/by-city?city=Missing"))!);
        using var missingName = await http.GetAsync("/api/Doctors/search");
        Assert.Equal(HttpStatusCode.BadRequest, missingName.StatusCode);
        Assert.True((await missingName.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty("name", out _));
    }

    [Fact]
    public async Task AvailableQueryRequiresCoveringHoursAndExcludesConflicts()
    {
        using var http = clinic.OpenClient();
        await using var db = clinic.OpenContext();
        var doctor = Doctor("Scheduled", new Specialization { Name = "Schedule specialty" });
        doctor.City = "Schedule City";
        var date = DateTime.SpecifyKind(DateTime.Today.AddDays(14),DateTimeKind.Unspecified);
        db.WorkingHours.Add(new WorkingHour { Doctor = doctor, DayOfWeek = date.DayOfWeek,
            StartTime = TimeSpan.FromHours(9), EndTime = TimeSpan.FromHours(10) });
        await db.SaveChangesAsync();
        db.Add(new MediCare.Data.Scheduling.DoctorOffering { DoctorId=doctor.DoctorId,TypeId=1,DurationMinutes=30,Fee=250,Currency="EGP",Active=true });
        await db.SaveChangesAsync();
        var route = $"/api/Doctors/available?date={date:yyyy-MM-dd}&startTime=09:00&endTime=";
        var matching = await http.GetFromJsonAsync<JsonElement[]>(route + "09:30");
        Assert.Equal(doctor.DoctorId, Assert.Single(matching!).GetProperty("doctorId").GetInt32());
        Assert.Empty((await http.GetFromJsonAsync<JsonElement[]>(route + "10:01"))!);
        var appointment = new Appointment
        {
            DoctorId = doctor.DoctorId, Patient = new Patient { FullName = "Directory test patient" },
            StartDateTime = date.AddHours(9), EndDateTime = date.AddHours(9.5), Status = AppointmentStatus.Confirmed,
            StartUtc = TimeZoneInfo.ConvertTimeToUtc(date.AddHours(9),TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo")),
            EndUtc = TimeZoneInfo.ConvertTimeToUtc(date.AddHours(9.5),TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo"))
        };
        db.Appointments.Add(appointment);
        await db.SaveChangesAsync();
        Assert.Empty((await http.GetFromJsonAsync<JsonElement[]>(route + "09:30"))!);
        Assert.Single((await http.GetFromJsonAsync<JsonElement[]>(route.Replace("09:00","09:30") + "10:00"))!);
        var dateSlots = await http.GetFromJsonAsync<JsonElement>($"/api/Availability/doctor/{doctor.DoctorId}?date={date:yyyy-MM-dd}&slotDurationMinutes=5");
        var adjacent = Assert.Single(dateSlots.GetProperty("availableSlots").EnumerateArray());
        Assert.Equal(date.AddHours(9.5),adjacent.GetProperty("startDateTime").GetDateTime());
        Assert.Equal(date.AddHours(10),adjacent.GetProperty("endDateTime").GetDateTime());
        appointment.Status = AppointmentStatus.Completed;
        await db.SaveChangesAsync();
        Assert.Single((await http.GetFromJsonAsync<JsonElement[]>(route + "09:30"))!);
        appointment.Status = AppointmentStatus.Cancelled;
        await db.SaveChangesAsync();
        Assert.Single((await http.GetFromJsonAsync<JsonElement[]>(route + "09:30"))!);
        db.DoctorVacations.Add(new DoctorVacation { DoctorId = doctor.DoctorId, StartDate = date, EndDate = date, Reason = "Private staff reason" });
        await db.SaveChangesAsync();
        Assert.Empty((await http.GetFromJsonAsync<JsonElement[]>(route + "09:30"))!);
        var vacationList = await http.GetFromJsonAsync<JsonElement[]>($"/api/DoctorVacations/doctor/{doctor.DoctorId}");
        var publicVacation = Assert.Single(vacationList!);
        Assert.False(publicVacation.TryGetProperty("reason", out _));
        Assert.DoesNotContain("Private staff reason", publicVacation.GetRawText());
        using var invalid = await http.GetAsync(route + "09:00");
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal("Please provide a valid date and time range.", await invalid.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ScopedRepositorySeesTransactionAndIndependentContextSeesOutcome(bool commit)
    {
        using var scope = clinic.OpenScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<DepiDbContext>();
        var work = services.GetRequiredService<IUnitOfWork>();
        var repository = services.GetRequiredService<IDoctorRepository>();
        var name = commit ? "Committed" : "RolledBack";
        var doctor = Doctor(name, new Specialization { Name = name });
        doctor.City = "Transaction City";
        async Task Operation(CancellationToken token)
        {
            db.Doctors.Add(doctor);
            await work.SaveChangesAsync(token);
            Assert.Equal(name, (await repository.FindAsync(doctor.DoctorId, token))?.DisplayName);
            if (!commit)
                throw new InvalidOperationException("synthetic rollback");
        }
        if (commit)
            await work.ExecuteInTransactionAsync(Operation, CancellationToken.None);
        else
        {
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                work.ExecuteInTransactionAsync(Operation, CancellationToken.None));
            Assert.Equal("synthetic rollback", error.Message);
            Assert.Empty(db.ChangeTracker.Entries());
        }
        await using var independent = clinic.OpenContext();
        Assert.Equal(commit, await independent.Doctors.AnyAsync(d => d.DisplayName == name));
        Assert.Equal(commit, await independent.Specializations.AnyAsync(s => s.Name == name));
        Assert.Equal(commit, await independent.Users.AnyAsync(u => u.FullName == name));
    }
}
