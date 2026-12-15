using System.Net.Http.Json;
using System.Text.Json;
using DepiProject.Model;
using MediCare.Data.Scheduling;
using MediCare.Services.Booking;
using MediCare.Services.Clinical;
using MediCare.Services.Finance;
using MediCare.Services.Notifications;
using MediCare.Services.Operations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MediCare.IntegrationTests;

public sealed class DemoClinicTests(ClinicFixture fixture) : BookingTestBase(fixture), IClassFixture<ClinicFixture>
{
    private static async Task<T> Result<T>(Task<HttpResponseMessage> action)
    {
        using var response = await action;
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    [Fact]
    public async Task SeedSyntheticClinic()
    {
        using var manager = clinic.OpenClient();
        using var desk = clinic.OpenClient();
        using var doctor = clinic.OpenClient();
        using var patient = clinic.OpenClient();
        await Login(manager, ClinicFixture.ManagerEmail);
        var password = clinic.Password;
        (await manager.PostAsJsonAsync("/api/Manager/create-receptionist", new
        {
            email = "desk@demo.invalid", fullName = "سلمى حسن", password
        })).EnsureSuccessStatusCode();
        await Login(desk, "desk@demo.invalid");
        var walkIn = await Result<DeskPatient>(desk.PostAsJsonAsync(Profiles,
            new RegisterProfile("مينا عادل", "01100000004", null)));
        foreach (var alias in new[] { "patient", "second" })
        {
            (await patient.PostAsJsonAsync("/api/Auth/register-patient", new
            {
                email = alias + "@demo.invalid", fullName = alias == "patient" ? "ليلى أحمد" : "كريم عمر",
                phoneNumber = alias == "patient" ? "01000000011" : "01000000012",
                password, confirmPassword = password
            })).EnsureSuccessStatusCode();
        }
        await Login(patient, "patient@demo.invalid");
        await using var db = clinic.OpenContext();
        int primary = 0;
        string[] names = ["الطب العام", "الأمراض الجلدية", "أمراض القلب", "طب الأطفال"];
        for (int i = 0; i < names.Length; i++)
        {
            var specialty = new Specialization { Name = names[i], IsActive = true };
            db.Add(specialty);
            await db.SaveChangesAsync();
            using var guest = clinic.OpenClient();
            var result = await Result<JsonElement>(guest.PostAsJsonAsync("/api/Auth/apply-doctor", new
            {
                email = new[] { "doctor", "nour", "sami", "pending" }[i] + "@demo.invalid",
                displayName = new[] { "منى إبراهيم", "نور علي", "سامي محمود", "رنا خالد" }[i],
                city = i == 1 ? "الإسكندرية" : "القاهرة", specializationId = specialty.SpecializationId,
                phoneNumber = $"0120000000{i}", password, confirmPassword = password
            }));
            int id = result.GetProperty("doctorId").GetInt32();
            if (i == 3) continue; // Pending manager decision.
            if (i == 0) primary = id;
            (await manager.PutAsJsonAsync($"/api/Manager/doctor-applications/{id}/decision",
                new { isApproved = true })).EnsureSuccessStatusCode();
            db.Add(new DoctorOffering { DoctorId = id, TypeId = 1, DurationMinutes = 30,
                Fee = 300 + 50 * i, Currency = "EGP", Active = true });
            foreach (var day in Enum.GetValues<DayOfWeek>())
                db.Add(new WorkingHour { DoctorId = id, DayOfWeek = day,
                    StartTime = TimeSpan.FromHours(8), EndTime = TimeSpan.FromHours(20) });
            await db.SaveChangesAsync();
        }
        await Login(doctor, "doctor@demo.invalid");
        var terms = await patient.GetFromJsonAsync<JsonElement>($"/api/scheduling/doctor/{primary}/terms");
        var version = terms.GetProperty("offerings")[0].GetProperty("termsVersion").GetString()!;
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");
        var today = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zone).Date;
        BookingRequest Slot(int day, int hour) => new(primary, 1,
            TimeZoneInfo.ConvertTimeToUtc(today.AddDays(day).AddHours(hour), zone),
            version, Guid.NewGuid(), true, "زيارة تجريبية");
        async Task<Receipt> Book(int day, int hour) => await Read(await patient.PostAsJsonAsync(Route, Slot(day, hour)));

        clinic.Clock.FixedUtc = DateTimeOffset.UtcNow.AddDays(-8);
        var paid = await Book(-3, 9);
        var partial = await Book(-2, 10);
        var unpaid = await Book(-1, 11);
        var missed = await Book(-1, 13);
        var waiting = await Book(0, 10);
        await Book(0, 14);
        foreach (var visit in new[] { paid, partial, unpaid })
        {
            clinic.Clock.FixedUtc = visit.StartUtc;
            await Read(await Act(desk, visit, "check-in", 1));
            await Read(await Act(doctor, visit, "start", 2));
            var info = await doctor.GetFromJsonAsync<JsonElement>("/api/clinical/visits/" + visit.Reference);
            var root = "/api/clinical/appointments/" + info.GetProperty("visit").GetProperty("appointmentId").GetInt32();
            var record = root + "/record";
            var rx = root + "/prescription";
            (await doctor.PutAsJsonAsync(record, new MedicalRecordInput(0, "زيارة متابعة تجريبية", "بيانات تدريبية فقط", "Training only"))).EnsureSuccessStatusCode();
            var draft = await Result<PrescriptionVersionDto>(doctor.PutAsJsonAsync(rx,
                new PrescriptionDraftInput(0, 0, "Demo only", [new PrescriptionItemInput("Sample item", "Demo", "Example", "Training only")])));
            var final = await Result<PrescriptionVersionDto>(doctor.PostAsJsonAsync(rx + "/finalize",
                new PrescriptionTransitionInput(draft.Id, draft.Revision)));
            if (visit == paid)
            {
                var image = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADElEQVR4nGNgYGAAAAAEAAH2FzhVAAAAAElFTkSuQmCC");
                (await doctor.PostAsync(root + "/documents", new MultipartFormDataContent
                    { { new ByteArrayContent(image), "file", "demo.png" } })).EnsureSuccessStatusCode();
            }
            await Read(await Act(doctor, visit, "complete", 3));
            var current = await doctor.GetFromJsonAsync<MedicalRecordDto>(record);
            var ready = await Result<MedicalRecordDto>(doctor.PostAsJsonAsync(record + "/finalize", new { expectedVersion = current!.Version }));
            (await doctor.PostAsJsonAsync(record + "/release", new { expectedVersion = ready.Version })).EnsureSuccessStatusCode();
            (await doctor.PostAsJsonAsync(rx + "/release", new PrescriptionTransitionInput(final.Id, final.Revision))).EnsureSuccessStatusCode();
            if (visit != unpaid)
                (await desk.PostAsJsonAsync($"/api/finance/charges/{visit.Reference}/payments",
                    new RecordPaymentRequest(visit == paid ? 300m : 100m, visit == paid ? "Cash" : "Card", Guid.NewGuid(), null))).EnsureSuccessStatusCode();
        }
        clinic.Clock.FixedUtc = missed.EndUtc.AddMinutes(5);
        await Read(await Act(desk, missed, "no-show", 1));
        clinic.Clock.FixedUtc = waiting.StartUtc;
        await Read(await Act(desk, waiting, "check-in", 1));
        clinic.Clock.FixedUtc = null;
        await Book(4, 9);
        await Read(await desk.PostAsJsonAsync($"{Profiles}/{walkIn.Id}/bookings", Slot(4, 12)));
        var cancelled = await Book(5, 10);
        (await patient.PostAsJsonAsync(Changes(cancelled, "cancel"),
            new ChangeRequest(1, Guid.NewGuid(), "إلغاء تجريبي"))).EnsureSuccessStatusCode();
        await Book(6, 10);
        var start = today.AddDays(6).AddHours(10);
        var leave = await Result<LeaveView>(doctor.PostAsJsonAsync("/api/leave",
            new SubmitLeave(start, start.AddHours(1), "إجازة تجريبية")));
        var path = "/api/leave/" + leave.Id;
        var impact = await manager.GetFromJsonAsync<LeaveImpact>(path + "/impact");
        Assert.Equal(1, impact!.Count);
        (await manager.PostAsJsonAsync(path + "/approve", new LeaveDecision(1, "Demo decision", impact.Revision, true))).EnsureSuccessStatusCode();
        (await doctor.PostAsJsonAsync("/api/leave", new SubmitLeave(start.AddDays(2), start.AddDays(2).AddHours(1), "بانتظار المراجعة"))).EnsureSuccessStatusCode();
        using var scope = clinic.OpenScope();
        await scope.ServiceProvider.GetRequiredService<NotificationProcessor>().ProcessPendingAsync(default);
        var charges = await desk.GetFromJsonAsync<ChargeSummary[]>("/api/finance/charges");
        Assert.Equal(400m, charges!.Sum(c => c.TotalPaid));
        Assert.Equal(500m, charges!.Sum(c => c.OutstandingBalance));
        if (Guid.TryParseExact(Environment.GetEnvironmentVariable("MEDICARE_DEMO_RUN"), "N", out var run))
            clinic.KeepDemo(run);
    }
}
