using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MediCare.Data.Booking;
using MediCare.Data.Clinical;
using MediCare.Data.Persistence;
using MediCare.Data.Scheduling;
using MediCare.Services.Booking;
using MediCare.Services.Clinical;
using MediCare.Services.Operations;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MediCare.IntegrationTests;

public sealed class ClinicalWorkflowTests(ClinicFixture fixture) : BookingTestBase(fixture), IClassFixture<ClinicFixture>
{
    private static async Task<T> Success<T>(Task<HttpResponseMessage> action)
    {
        using var response = await action;
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ClinicalRecordsRespectEncounterOwnershipAndRelease(bool clinicOnly)
    {
        using var patient = await Patient();
        using var otherPatient = await Patient();
        using var desk = await Desk();
        using var doctor = clinic.OpenClient();
        using var otherDoctor = clinic.OpenClient();
        using var manager = clinic.OpenClient();
        using var anonymous = clinic.OpenClient();
        await Login(manager, ClinicFixture.ManagerEmail);
        var slot = await Offering(patient);
        await AuthorizeLeaveDoctor(doctor, slot.DoctorId);
        await AuthorizeLeaveDoctor(otherDoctor, (await Offering(patient)).DoctorId);
        var receipt = clinicOnly
            ? await Read(await desk.PostAsJsonAsync(Profiles + "/" +
                (await Success<DeskPatient>(desk.PostAsJsonAsync(Profiles,
                    new RegisterProfile("Clinical desk patient", "01123456788", null)))).Id + "/bookings", slot))
            : await Read(await patient.PostAsJsonAsync(Route, slot));
        var visit = "/api/clinical/visits/" + receipt.Reference;
        Assert.Equal(HttpStatusCode.NotFound, (await doctor.GetAsync(visit)).StatusCode);
        clinic.Clock.FixedUtc = receipt.StartUtc.AddMinutes(-5);
        try
        {
            await Read(await Act(desk, receipt, "check-in", 1));
            await Read(await Act(doctor, receipt, "start", 2));
            Assert.Equal(HttpStatusCode.NotFound, (await otherDoctor.GetAsync(visit)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await desk.GetAsync(visit)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await manager.GetAsync(visit)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(visit)).StatusCode);
            int id = (await doctor.GetFromJsonAsync<JsonElement>(visit)).GetProperty("visit").GetProperty("appointmentId").GetInt32();
            var root = "/api/clinical/appointments/" + id;
            var recordPath = root + "/record";
            var patientPath = "/api/clinical/patients/me/records/" + id;
            var input = new MedicalRecordInput(0, "symptom", "diagnosis", "treatment");
            var writes = await Task.WhenAll(doctor.PutAsJsonAsync(recordPath, input), doctor.PutAsJsonAsync(recordPath, input));
            Assert.Single(writes, r => r.IsSuccessStatusCode);
            Assert.Single(writes, r => r.StatusCode == HttpStatusCode.Conflict);
            Assert.Equal(HttpStatusCode.NotFound, (await patient.GetAsync(patientPath)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await otherDoctor.PutAsJsonAsync(recordPath, input)).StatusCode);
            var draft = await doctor.GetFromJsonAsync<MedicalRecordDto>(recordPath);
            Assert.Equal("treatment", draft!.TreatmentNotes);
            var rx = root + "/prescription";
            var item = new PrescriptionItemInput("Test medication", "1 unit", "daily", "test instructions");
            var rxInput = new PrescriptionDraftInput(0, 0, "test directions", [item, item with { MedicationName = "Second" }]);
            var original = await Success<PrescriptionVersionDto>(doctor.PutAsJsonAsync(rx, rxInput));
            var finalized = await Success<PrescriptionVersionDto>(doctor.PostAsJsonAsync(rx + "/finalize", Target(original)));
            await Read(await Act(doctor, receipt, "complete", 3));
            draft = await doctor.GetFromJsonAsync<MedicalRecordDto>(recordPath);
            var final = await Success<MedicalRecordDto>(doctor.PostAsJsonAsync(recordPath + "/finalize", new { expectedVersion = draft!.Version }));
            Assert.Equal(HttpStatusCode.Conflict, (await doctor.PutAsJsonAsync(recordPath, input with { ExpectedVersion = final.Version })).StatusCode);
            await Success<MedicalRecordDto>(doctor.PostAsJsonAsync(recordPath + "/release", new { expectedVersion = final.Version }));
            Assert.Equal(HttpStatusCode.NotFound, (await otherPatient.GetAsync(patientPath)).StatusCode);
            if (clinicOnly) Assert.Equal(HttpStatusCode.NotFound, (await patient.GetAsync(patientPath)).StatusCode);
            else Assert.False((await patient.GetFromJsonAsync<JsonElement>(patientPath)).TryGetProperty("clinicalNotes", out _));
            var printPath = $"/api/clinical/prescriptions/{finalized.Id}/print";
            Assert.Equal(HttpStatusCode.NotFound, (await patient.GetAsync(printPath)).StatusCode);
            var released = await Success<PrescriptionVersionDto>(doctor.PostAsJsonAsync(rx + "/release", Target(finalized)));
            Assert.Equal(HttpStatusCode.NotFound, (await otherPatient.GetAsync(printPath)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await otherDoctor.GetAsync(printPath)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await desk.GetAsync(printPath)).StatusCode);
            var printed = await Success<PrescriptionVersionDto>(doctor.GetAsync(printPath));
            Assert.Equal("Booking Doctor", printed.DoctorName);
            Assert.Equal(clinicOnly ? "Clinical desk patient" : "Booking Patient", printed.PatientName);
            if (clinicOnly)
                Assert.Equal(HttpStatusCode.NotFound, (await patient.GetAsync(printPath)).StatusCode);
            else
            {
                var patientCopy = await Success<PrescriptionVersionDto>(patient.GetAsync(printPath));
                Assert.Equal(printed.PatientName, patientCopy.PatientName);
                Assert.Equal(printed.DoctorName, patientCopy.DoctorName);
            }
            var next = await Success<PrescriptionVersionDto>(doctor.PostAsJsonAsync(rx + "/supersede", Target(released)));
            Assert.Equal(HttpStatusCode.Conflict, (await doctor.PutAsJsonAsync(rx, rxInput with { VersionId = original.Id, ExpectedRevision = next.Revision })).StatusCode);
            var saved = await Success<PrescriptionVersionDto>(doctor.PutAsJsonAsync(rx, rxInput with { VersionId = next.Id, ExpectedRevision = next.Revision }));
            var ready = await Success<PrescriptionVersionDto>(doctor.PostAsJsonAsync(rx + "/finalize", Target(saved)));
            var before = await doctor.GetFromJsonAsync<MedicalRecordDto>(recordPath);
            Assert.Equal("Released", before!.Prescriptions[0].Status);
            await Success<PrescriptionVersionDto>(doctor.PostAsJsonAsync(rx + "/release", Target(ready)));
            var after = await doctor.GetFromJsonAsync<MedicalRecordDto>(recordPath);
            Assert.Equal(new[] { "Superseded", "Released" }, after!.Prescriptions.Select(v => v.Status));
            Assert.Equal(2, after.Prescriptions[1].Items.Count);
            if (!clinicOnly) await VerifyDocumentsAndFollowUp(root, id, patient, otherPatient, doctor, slot);
        }
        finally { clinic.Clock.FixedUtc = null; }
    }

    private static PrescriptionTransitionInput Target(PrescriptionVersionDto v) => new(v.Id, v.Revision);

    private async Task VerifyDocumentsAndFollowUp(string root, int appointmentId, HttpClient patient, HttpClient stranger, HttpClient doctor, BookingRequest slot)
    {
        var bytes = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADElEQVR4nGNgYGAAAAAEAAH2FzhVAAAAAElFTkSuQmCC");
        Task<HttpResponseMessage> Upload(byte[] content) => doctor.PostAsync(root + "/documents",
            new MultipartFormDataContent { { new ByteArrayContent(content), "file", "scan.png" } });
        Assert.Equal(HttpStatusCode.BadRequest, (await Upload(bytes[..10])).StatusCode);
        var doc = await Success<ClinicalDocumentDto>(Upload(bytes));
        var url = "/api/clinical/documents/" + doc.Id + "/download";
        Assert.Equal(HttpStatusCode.NotFound, (await patient.GetAsync(url)).StatusCode);
        (await doctor.PostAsync(root + "/documents/" + doc.Id + "/release", null)).EnsureSuccessStatusCode();
        Assert.Equal(bytes, await patient.GetByteArrayAsync(url));
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync(url)).StatusCode);
        await using var db = clinic.OpenContext();
        await db.Set<ClinicalDocument>().Where(d => d.Id == doc.Id).ExecuteUpdateAsync(q => q.SetProperty(d => d.Status, "Withdrawn"));
        Assert.Equal(HttpStatusCode.NotFound, (await patient.GetAsync(url)).StatusCode);

        await db.Set<MedicalRecord>().Where(r => r.AppointmentId == appointmentId).ExecuteUpdateAsync(q => q.SetProperty(r => EF.Property<DateTimeOffset?>(r, "FollowUpUntil"), slot.StartUtc.AddDays(10)));
        await VerifyFileCleanup(appointmentId, slot.DoctorId, bytes);
        db.Add(new DoctorOffering { DoctorId = slot.DoctorId, TypeId = 2, DurationMinutes = 30, Fee = 42, Currency = "EGP", Active = true });
        await db.SaveChangesAsync();
        var terms = await patient.GetFromJsonAsync<JsonElement>($"/api/scheduling/doctor/{slot.DoctorId}/terms");
        var token = terms.GetProperty("offerings").EnumerateArray().Single(t => t.GetProperty("typeId").GetInt32() == 2).GetProperty("termsVersion").GetString()!;
        var request = slot with { TypeId = 2, TermsVersion = token, StartUtc = slot.StartUtc.AddDays(7), IdempotencyKey = Guid.NewGuid() };
        Assert.Equal(HttpStatusCode.Conflict, (await stranger.PostAsJsonAsync(Route, request)).StatusCode);
        var writes = await Task.WhenAll(patient.PostAsJsonAsync(Route, request),
            patient.PostAsJsonAsync(Route, request with { IdempotencyKey = Guid.NewGuid(), StartUtc = request.StartUtc.AddMinutes(30) }));
        Assert.Single(writes, r => r.IsSuccessStatusCode);
        Assert.Single(writes, r => r.StatusCode == HttpStatusCode.Conflict);
        var booked = await Read(writes.Single(r => r.IsSuccessStatusCode));
        Assert.Equal(1, await db.Set<BookingRecord>().CountAsync(b => b.RecommendationRecordId != null && b.DoctorId == slot.DoctorId));
        await Read(await patient.PostAsJsonAsync(Changes(booked, "cancel"),
            new ChangeRequest(booked.Version, Guid.NewGuid(), "Release follow-up reservation")));
        await Read(await patient.PostAsJsonAsync(Route, request with { IdempotencyKey = Guid.NewGuid() }));
    }

    private async Task VerifyFileCleanup(int appointmentId, int doctorId, byte[] bytes)
    {
        var root = Directory.CreateTempSubdirectory("MediCare-ClinicalFiles-");
        try
        {
            var files = new LocalClinicalFileStore(root.FullName);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => files.SaveAsync(bytes, new CancellationToken(true)));
            Assert.Empty(root.GetFiles());

            await using var db = clinic.OpenContext();
            var actor = (await db.Doctors.FindAsync(doctorId))!.UserId;
            // A real failing SQL insert exercises compensation after the private file is written.
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE ClinicalDocuments ADD CONSTRAINT CK_TestDocumentFailure CHECK (FileName <> 'reject.png')");
            try
            {
                var service = new ClinicalService(new ClinicalStore(db), files, new EfUnitOfWork(db), clinic.Clock);
                await Assert.ThrowsAsync<DbUpdateException>(() => service.Upload(appointmentId, actor, "reject.png",
                    bytes.Length, new MemoryStream(bytes), CancellationToken.None));
                Assert.Empty(root.GetFiles());
            }
            finally { await db.Database.ExecuteSqlRawAsync("ALTER TABLE ClinicalDocuments DROP CONSTRAINT CK_TestDocumentFailure"); }
        }
        finally { root.Delete(true); }
    }
}
