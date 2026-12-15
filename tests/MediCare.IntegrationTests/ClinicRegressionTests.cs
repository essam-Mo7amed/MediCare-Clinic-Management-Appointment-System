using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DepiProject.Model.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MediCare.IntegrationTests;

public sealed class ClinicRegressionTests(ClinicFixture clinic) : IClassFixture<ClinicFixture>
{
    private const string PendingList = "/api/Manager/doctor-applications/pending";

    [Fact]
    public async Task SevenHistoricalMigrationsApplyAndAreANoOpOnAnExistingDatabase()
    {
        string[] historical =
        [
            "20261129164519_InitialClinicDatabase", "20261130001426_passReset",
            "20261130025604_AddDoctorReviewInformation", "20261204194938_AddDoctorCity",
            "20261204202127_AddWorkingHours", "20261204204159_AddDoctorVacations",
            "20261204205801_AddAppointments", "20261209044504_SchedulingTerms", "20261209125521_AtomicBooking", "20261209153825_AppointmentManagement", "20261209221833_DoctorLeaveImpact",
            "20261210233101_ClinicalRecordsAndPrescriptions", "20261211090105_ClinicalMvpCompletion",
            "20261211103634_FinanceBillingPayments", "20261211113824_NotificationsAndDelivery"
        ];
        await using var db = clinic.OpenContext();
        Assert.Equal(historical, db.Database.GetMigrations());
        Assert.Equal(historical, await db.Database.GetAppliedMigrationsAsync());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        var managerId = await db.Users.Where(u => u.Email == ClinicFixture.ManagerEmail)
            .Select(u => u.Id).SingleAsync();

        await db.Database.MigrateAsync();
        await using var reopened = clinic.OpenContext();
        Assert.Equal(historical, await reopened.Database.GetAppliedMigrationsAsync());
        Assert.True(await reopened.Users.AnyAsync(u => u.Id == managerId && u.IsActive));
    }

    [Fact]
    public void RuntimeSqlServerModelMatchesTheLastMigrationSnapshot()
    {
        using var db = clinic.OpenContext();
        Assert.True(db.Database.IsSqlServer());
        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task BootstrappedManagerCanLogInAndCreateASpecialization()
    {
        using var manager = clinic.OpenClient();
        var login = await Login(manager, ClinicFixture.ManagerEmail, "Manager");
        await using var db = clinic.OpenContext();
        var account = await db.Users.SingleAsync(u => u.Email == ClinicFixture.ManagerEmail);
        Assert.Equal(account.Id, login.GetProperty("userId").GetString());
        Assert.True(account.IsActive);
        Assert.Equal(new[] { "Doctor", "Manager", "Patient", "Receptionist" },
            await db.Roles.OrderBy(r => r.Name).Select(r => r.Name).ToArrayAsync());
        Assert.True(await db.UserRoles.AnyAsync(ur => ur.UserId == account.Id &&
            db.Roles.Any(r => r.Id == ur.RoleId && r.Name == "Manager")));

        var specialty = await CreateSpecialty(manager, "Cardiology");
        var saved = await db.Specializations.SingleAsync(s => s.SpecializationId == specialty);
        Assert.Equal("Cardiology", saved.Name);
        Assert.True(saved.IsActive);
    }

    [Fact]
    public async Task InvalidPatientRegistrationReportsValidationErrorsAndWritesNothing()
    {
        using var client = clinic.OpenClient();
        const string email = "invalid@arc01.invalid";
        using var response = await client.PostAsJsonAsync("/api/Auth/register-patient",
            PatientRequest(email, "wrong confirmation"));
        var body = await Json(response, HttpStatusCode.BadRequest);
        Assert.True(body.GetProperty("errors").GetProperty("ConfirmPassword").GetArrayLength() > 0);
        await using var db = clinic.OpenContext();
        Assert.False(await db.Users.AnyAsync(u => u.Email == email));
        Assert.False(await db.Patients.AnyAsync(p => p.Email == email));
    }

    [Fact]
    public async Task RegisteredPatientGetsLinkedProfileAndCannotListManagerApplications()
    {
        using var patient = clinic.OpenClient();
        const string email = "patient@arc01.invalid";
        using var response = await patient.PostAsJsonAsync("/api/Auth/register-patient",
            PatientRequest(email, clinic.Password));
        var registration = await Json(response, HttpStatusCode.OK);
        var id = registration.GetProperty("patientId").GetInt32();
        var userId = registration.GetProperty("userId").GetString();
        await using var db = clinic.OpenContext();
        var saved = await db.Patients.SingleAsync(p => p.PatientId == id);
        Assert.Equal(userId, saved.UserId);
        Assert.Equal(email, saved.Email);
        Assert.True(saved.IsActive);
        var login = await Login(patient, email, "Patient");
        Assert.Equal(userId, login.GetProperty("userId").GetString());
        using var denied = await patient.GetAsync(PendingList);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
    }

    [Fact]
    public async Task DoctorIsPrivateAndUnprivilegedUntilAuthorizedManagerApproval()
    {
        using var manager = clinic.OpenClient();
        var managerLogin = await Login(manager, ClinicFixture.ManagerEmail, "Manager");
        using var guest = clinic.OpenClient();
        const string email = "applicant@arc01.invalid";
        var doctorId = await ApplyDoctor(guest, email, await CreateSpecialty(manager, "Neurology"));
        string decision = DecisionRoute(doctorId);
        using var pendingLogin = await guest.PostAsJsonAsync("/api/Auth/login", new { email, clinic.Password });
        var denied = await Json(pendingLogin, HttpStatusCode.Forbidden);
        Assert.False(denied.TryGetProperty("token", out _));

        using var directory = await guest.GetAsync("/api/Doctors");
        var before = await Json(directory, HttpStatusCode.OK);
        Assert.DoesNotContain(before.EnumerateArray(), d => d.GetProperty("doctorId").GetInt32() == doctorId);
        using var anonymousApproval = await guest.PutAsJsonAsync(decision, new { isApproved = true });
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousApproval.StatusCode);
        using var patient = clinic.OpenClient();
        const string patientEmail = "approval-patient@arc01.invalid";
        using var registration = await patient.PostAsJsonAsync("/api/Auth/register-patient",
            PatientRequest(patientEmail, clinic.Password));
        Assert.Equal(HttpStatusCode.OK, registration.StatusCode);
        await Login(patient, patientEmail, "Patient");
        using var forbidden = await patient.PutAsJsonAsync(decision, new { isApproved = true });
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        await using var db = clinic.OpenContext();
        var pending = await db.Doctors.AsNoTracking().SingleAsync(d => d.DoctorId == doctorId);
        Assert.Equal(DoctorApprovalStatus.Pending, pending.ApprovalStatus);
        Assert.Null(pending.ReviewedByUserId);
        Assert.False(await db.UserRoles.AnyAsync(ur => ur.UserId == pending.UserId));
        using var list = await manager.GetAsync(PendingList);
        var applications = await Json(list, HttpStatusCode.OK);
        Assert.Contains(applications.EnumerateArray(), d => d.GetProperty("doctorId").GetInt32() == doctorId &&
            d.GetProperty("approvalStatus").GetString() == "Pending");

        using var approval = await manager.PutAsJsonAsync(decision, new { isApproved = true });
        var result = await Json(approval, HttpStatusCode.OK);
        Assert.Equal("Approved", result.GetProperty("approvalStatus").GetString());
        var approved = await db.Doctors.AsNoTracking().SingleAsync(d => d.DoctorId == doctorId);
        Assert.Equal(DoctorApprovalStatus.Approved, approved.ApprovalStatus);
        Assert.Equal(managerLogin.GetProperty("userId").GetString(), approved.ReviewedByUserId);
        Assert.NotNull(approved.ReviewedAt);
        using var publicDirectory = await guest.GetAsync("/api/Doctors");
        var entries = await Json(publicDirectory, HttpStatusCode.OK);
        var entry = Assert.Single(entries.EnumerateArray(), d => d.GetProperty("doctorId").GetInt32() == doctorId);
        Assert.Equal("Neurology", entry.GetProperty("specializationName").GetString());
        Assert.Equal("Test Doctor", entry.GetProperty("displayName").GetString());
        Assert.Equal("Cairo", entry.GetProperty("city").GetString());
        var doctorLogin = await Login(guest, email, "Doctor");
        Assert.Equal(approved.UserId, doctorLogin.GetProperty("userId").GetString());
    }

    [Fact]
    public async Task PublishedTermsYieldGridSlotsAndVacationSuppressesThem()
    {
        using var manager = clinic.OpenClient();
        await Login(manager, ClinicFixture.ManagerEmail, "Manager");
        using var guest = clinic.OpenClient();
        var doctorId = await ApplyDoctor(guest, "schedule@arc01.invalid", await CreateSpecialty(manager, "Dermatology"));
        using var decision = await manager.PutAsJsonAsync(DecisionRoute(doctorId), new { isApproved = true });
        Assert.Equal(HttpStatusCode.OK, decision.StatusCode);

        // Safely beyond both UTC and server-local "today" even across midnight.
        var day = DateTime.Today.AddDays(7);
        var query = FormattableString.Invariant($"/api/Availability/doctor/{doctorId}?date={day:yyyy-MM-dd}");
        using var hours = await manager.PostAsJsonAsync($"/api/WorkingHours/doctor/{doctorId}",
            new { dayOfWeek = day.DayOfWeek, startTime = "09:00:00", endTime = "10:00:00" });
        var hour = await Json(hours, HttpStatusCode.Created);
        var hourId = hour.GetProperty("workingHourId").GetInt32();
        Assert.Equal(doctorId, hour.GetProperty("doctorId").GetInt32());
        await using var db = clinic.OpenContext();
        var stored = await db.WorkingHours.SingleAsync(w => w.WorkingHourId == hourId);
        Assert.Equal(doctorId, stored.DoctorId);
        Assert.Equal(day.DayOfWeek, stored.DayOfWeek);
        Assert.Equal(TimeSpan.FromHours(9), stored.StartTime);
        Assert.Equal(TimeSpan.FromHours(10), stored.EndTime);

        var unconfigured = await guest.GetFromJsonAsync<JsonElement>(query);
        Assert.Empty(unconfigured.GetProperty("availableSlots").EnumerateArray());
        var offerPath = $"/api/scheduling/doctor/{doctorId}/offerings/";
        var terms = new { durationMinutes=30, fee=350.25m, active=true };
        Assert.Equal(HttpStatusCode.Unauthorized,(await guest.PutAsJsonAsync(offerPath+"1",terms)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await manager.PutAsJsonAsync(offerPath+"3",terms)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await manager.PutAsJsonAsync(offerPath+"1", new { durationMinutes=17, fee=1, active=true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await manager.PutAsJsonAsync(offerPath+"1",terms)).StatusCode);
        var publicTerms = await guest.GetFromJsonAsync<JsonElement>($"/api/scheduling/doctor/{doctorId}/terms");
        Assert.Equal(350.25m,publicTerms.GetProperty("offerings")[0].GetProperty("fee").GetDecimal());
        using var clinician = clinic.OpenClient();
        await Login(clinician,"schedule@arc01.invalid","Doctor");
        var own = await clinician.GetFromJsonAsync<JsonElement>("/api/scheduling/mine");
        Assert.Equal(doctorId,own.GetProperty("doctorId").GetInt32());
        Assert.Equal(HttpStatusCode.Forbidden,(await clinician.PutAsJsonAsync(offerPath+"1",terms)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await manager.PutAsJsonAsync(offerPath+"2", new { durationMinutes=15, fee=0, active=false })).StatusCode);
        var disabled = await guest.GetFromJsonAsync<JsonElement>(query+"&typeId=2");
        Assert.Empty(disabled.GetProperty("availableSlots").EnumerateArray());
        using var first = await guest.GetAsync(query);
        var availability = await Json(first, HttpStatusCode.OK);
        Assert.True(availability.GetProperty("isAvailable").GetBoolean());
        Assert.Equal(doctorId, availability.GetProperty("doctorId").GetInt32());
        var slots = availability.GetProperty("availableSlots").EnumerateArray().ToArray();
        Assert.Equal(7,slots.Length);
        for (var i=0;i<slots.Length;i++) AssertSlot(slots[i],day.AddHours(9).AddMinutes(5*i));

        using var vacation = await manager.PostAsJsonAsync($"/api/DoctorVacations/doctor/{doctorId}",
            new { startDate = day, endDate = day });
        var vacationId = (await Json(vacation, HttpStatusCode.Created)).GetProperty("doctorVacationId").GetInt32();
        var absence = await db.DoctorVacations.SingleAsync(v => v.DoctorVacationId == vacationId);
        Assert.Equal(doctorId, absence.DoctorId);
        Assert.Equal(day, absence.StartDate);
        Assert.Equal(day, absence.EndDate);
        using var second = await guest.GetAsync(query);
        var blocked = await Json(second, HttpStatusCode.OK);
        Assert.False(blocked.GetProperty("isAvailable").GetBoolean());
        Assert.Empty(blocked.GetProperty("availableSlots").EnumerateArray());

        var appointment = new DepiProject.Model.Appointment {
            DoctorId = doctorId, Patient = new DepiProject.Model.Patient { FullName="Historic patient" },
            StartDateTime = day.AddHours(9), EndDateTime = day.AddHours(9.5),
            Status = AppointmentStatus.Pending
        };
        db.Appointments.Add(appointment);
        await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.Conflict,(await manager.DeleteAsync($"/api/WorkingHours/{hourId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await manager.PutAsJsonAsync(offerPath+"1",terms)).StatusCode);
        Assert.True(await db.WorkingHours.AnyAsync(w => w.WorkingHourId == hourId));
    }

    [Fact]
    public async Task ProvisionedReceptionistCanLogInWithOnlyTheReceptionistRole()
    {
        using var manager = clinic.OpenClient();
        await Login(manager, ClinicFixture.ManagerEmail, "Manager");
        const string email = "reception@arc01.invalid";
        using var response = await manager.PostAsJsonAsync("/api/Manager/create-receptionist",
            new { email, fullName = "Test Reception", clinic.Password });
        var account = await Json(response, HttpStatusCode.OK);
        Assert.Equal("Receptionist", account.GetProperty("role").GetString());
        await using var db = clinic.OpenContext();
        var user = await db.Users.SingleAsync(u => u.Email == email);
        Assert.True(user.IsActive);
        Assert.Equal(user.Id, account.GetProperty("userId").GetString());
        using var receptionist = clinic.OpenClient();
        await Login(receptionist, email, "Receptionist");
    }

    private object PatientRequest(string email, string confirmPassword) =>
        new { email, fullName = "Test Patient", phoneNumber = "01234567890", clinic.Password, confirmPassword };

    private async Task<JsonElement> Login(HttpClient client, string email, string role)
    {
        using var response = await client.PostAsJsonAsync("/api/Auth/login", new { email, clinic.Password });
        var body = await Json(response, HttpStatusCode.OK);
        Assert.Equal(email, body.GetProperty("email").GetString());
        Assert.Equal(role, Assert.Single(body.GetProperty("roles").EnumerateArray()).GetString());
        var token = body.GetProperty("token").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return body;
    }

    private static async Task<int> CreateSpecialty(HttpClient manager, string name)
    {
        using var response = await manager.PostAsJsonAsync("/api/Specializations", new { name });
        var body = await Json(response, HttpStatusCode.Created);
        Assert.Equal(name, body.GetProperty("name").GetString());
        return body.GetProperty("specializationId").GetInt32();
    }

    [Fact]
    public async Task PreMergeDoctorApplicationAcceptsOriginalFieldsWithoutCity()
    {
        using var manager = clinic.OpenClient();
        await Login(manager, ClinicFixture.ManagerEmail, "Manager");
        var specialty = await CreateSpecialty(manager, "Original Auth contract");
        using var guest = clinic.OpenClient();
        using var response = await guest.PostAsJsonAsync("/api/Auth/apply-doctor", new
        {
            email = "original-auth@arc01.invalid", displayName = "Original application",
            specializationId = specialty, phoneNumber = "01234567890",
            clinic.Password, confirmPassword = clinic.Password
        });
        var application = await Json(response, HttpStatusCode.OK);
        Assert.Equal("Pending", application.GetProperty("approvalStatus").GetString());
        var doctorId = application.GetProperty("doctorId").GetInt32();
        await using var db = clinic.OpenContext();
        var doctor = await db.Doctors.SingleAsync(d => d.DoctorId == doctorId);
        Assert.Equal(string.Empty, doctor.City);
        foreach (var phoneNumber in new[] { "01234567890", "01300000000" })
        {
            using var invalid = await guest.PostAsJsonAsync("/api/Auth/apply-doctor", new
            {
                email = "duplicate@arc01.invalid", displayName = "Other applicant",
                specializationId = specialty, phoneNumber, clinic.Password, confirmPassword = clinic.Password
            });
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        }
        Assert.Equal(DoctorApprovalStatus.Pending, doctor.ApprovalStatus);
    }

    private async Task<int> ApplyDoctor(HttpClient client, string email, int specialty)
    {
        using var response = await client.PostAsJsonAsync("/api/Auth/apply-doctor", new
        {
            email, displayName = "Test Doctor", city = "Cairo", specializationId = specialty,
            phoneNumber = email.StartsWith("schedule") ? "01000000002" : "01000000001",
            clinic.Password, confirmPassword = clinic.Password
        });
        var body = await Json(response, HttpStatusCode.OK);
        Assert.Equal("Pending", body.GetProperty("approvalStatus").GetString());
        return body.GetProperty("doctorId").GetInt32();
    }

    private static string DecisionRoute(int doctorId) => $"/api/Manager/doctor-applications/{doctorId}/decision";

    private static void AssertSlot(JsonElement slot, DateTime start)
    {
        Assert.Equal(start, slot.GetProperty("startDateTime").GetDateTime());
        Assert.Equal(start.AddMinutes(30), slot.GetProperty("endDateTime").GetDateTime());
    }

    private static async Task<JsonElement> Json(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
}
