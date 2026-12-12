using System.Security.Cryptography;
using System.Text;
using MediCare.Services.Persistence;

namespace MediCare.Services.Clinical;

public sealed class ClinicalService(
    IClinicalStore store,
    IClinicalFileStore files,
    IUnitOfWork work,
    TimeProvider clock
)
{
    private const long MaximumDocumentBytes = 10 * 1024 * 1024;

    public async Task<object> Encounter(Guid reference, string actor, CancellationToken ct)
    {
        var id = await store.Resolve(reference, actor, ct) ?? throw Missing();
        var visit = await store.AssignedAppointment(id, actor, ct) ?? throw Missing();
        if (visit.Status is not ("InProgress" or "Completed")) throw Missing();
        var record = await store.DoctorRecord(id, actor, ct);
        return new { visit, record = record is null ? null : Map(record, true),
            history = await DoctorPatientHistory(visit.PatientId, actor, ct) };
    }

    public async Task<MedicalRecordDto> DoctorRecord(int appointmentId, string actor, CancellationToken ct) =>
        Map(await store.DoctorRecord(appointmentId, actor, ct)
            ?? throw Missing(), includePrivate: true);

    public async Task<MedicalRecordDto> SaveDraft(int appointmentId, string actor, MedicalRecordInput input, CancellationToken ct)
    {
        var appointment = await store.AssignedAppointment(appointmentId, actor, ct) ?? throw Missing();
        if (appointment.Status is not ("InProgress" or "Completed"))
            throw new ClinicalError(409, "The assigned visit must be in progress or completed.");
        var values = Normalize(input.Symptoms, input.Diagnosis, input.TreatmentPlan);
        var record = await store.DoctorRecord(appointmentId, actor, ct);
        var now = clock.GetUtcNow();
        if (record is null)
        {
            if (input.ExpectedVersion != 0) throw Conflict();
            record = new MedicalRecord
            {
                AppointmentId = appointmentId,
                DoctorId = appointment.DoctorId,
                PatientId = appointment.PatientId,
                Symptoms = values.symptoms,
                Diagnosis = values.diagnosis,
                TreatmentNotes = values.treatment,
                Status = "Draft",
                Version = 1,
                CreatedUtc = now,
                UpdatedUtc = now
            };
            store.Add(record);
        }
        else
        {
            EnsureVersion(record.Version, input.ExpectedVersion);
            if (record.Status != "Draft") throw new ClinicalError(409, "Finalized records are immutable. Append an amendment instead.");
            record.Symptoms = values.symptoms; record.Diagnosis = values.diagnosis; record.TreatmentNotes = values.treatment;
            record.Version++; record.UpdatedUtc = now;
        }
        if ((input.AllergyStatus == "Reported") != !string.IsNullOrWhiteSpace(input.Allergies))
            throw new ClinicalError(400, "Specify allergies only for reported allergies.");
        if (input.FollowUpUntil is { } until && until <= now)
            throw new ClinicalError(400, "Follow-up eligibility must end in the future.");
        record.ClinicalNotes = input.ClinicalNotes?.Trim();
        record.AllergyStatus = input.AllergyStatus;
        record.Allergies = input.Allergies?.Trim();
        record.MedicalHistory = input.MedicalHistory?.Trim();
        record.FollowUpUntil = input.FollowUpUntil;
        await work.SaveChangesAsync(ct);
        return Map(record, includePrivate: true);
    }

    public async Task<MedicalRecordDto> FinalizeRecord(int appointmentId, string actor, int expectedVersion, CancellationToken ct)
    {
        var appointment = await store.AssignedAppointment(appointmentId, actor, ct) ?? throw Missing();
        if (appointment.Status != "Completed")
            throw new ClinicalError(409, "Complete the consultation before finalizing its record.");
        var record = await store.DoctorRecord(appointmentId, actor, ct) ?? throw Missing();
        EnsureVersion(record.Version, expectedVersion);
        if (record.Status != "Draft") throw new ClinicalError(409, "Only a draft can be finalized.");
        if (string.IsNullOrWhiteSpace(record.Symptoms) || string.IsNullOrWhiteSpace(record.Diagnosis) || string.IsNullOrWhiteSpace(record.TreatmentNotes))
            throw new ClinicalError(400, "Symptoms, diagnosis, and treatment notes are required.");
        record.Status = "Finalized"; record.FinalizedUtc = clock.GetUtcNow(); record.Version++; record.UpdatedUtc = clock.GetUtcNow();
        await work.SaveChangesAsync(ct);
        return Map(record, includePrivate: true);
    }

    public async Task<MedicalRecordDto> ReleaseRecord(int appointmentId, string actor, int expectedVersion, CancellationToken ct)
    {
        var record = await store.DoctorRecord(appointmentId, actor, ct) ?? throw Missing();
        EnsureVersion(record.Version, expectedVersion);
        if (record.Status != "Finalized") throw new ClinicalError(409, "Finalize the record before releasing it to the patient.");
        record.Status = "Released"; record.ReleasedUtc = clock.GetUtcNow(); record.Version++; record.UpdatedUtc = clock.GetUtcNow();
        await work.SaveChangesAsync(ct);
        return Map(record, includePrivate: true);
    }

    public async Task<MedicalRecordDto> Amend(int appointmentId, string actor, MedicalRecordAmendmentInput input, CancellationToken ct)
    {
        var record = await store.DoctorRecord(appointmentId, actor, ct) ?? throw Missing();
        EnsureVersion(record.Version, input.ExpectedVersion);
        if (record.Status is not ("Finalized" or "Released")) throw new ClinicalError(409, "Only a finalized record can be amended.");
        var values = Normalize(input.Symptoms, input.Diagnosis, input.TreatmentNotes);
        record.Amendments.Add(new MedicalRecordAmendment
        {
            Version = record.Version + 1,
            ActorId = actor,
            Reason = Clean(input.Reason),
            Symptoms = values.symptoms,
            Diagnosis = values.diagnosis,
            TreatmentNotes = values.treatment,
            CreatedUtc = clock.GetUtcNow()
        });
        record.Version++; record.UpdatedUtc = clock.GetUtcNow();
        await work.SaveChangesAsync(ct);
        return Map(record, includePrivate: true);
    }

    public async Task<IReadOnlyList<MedicalRecordDto>> PatientHistory(string actor, CancellationToken ct) =>
        (await store.PatientRecords(actor, ct)).Select(record => Map(record, includePrivate: false)).ToArray();

    public async Task<MedicalRecordDto> PatientRecord(int appointmentId, string actor, CancellationToken ct) =>
        Map(await store.PatientRecord(appointmentId, actor, ct) ?? throw Missing(), includePrivate: false);

    public async Task<IReadOnlyList<MedicalRecordDto>> DoctorPatientHistory(int patientId, string actor, CancellationToken ct) =>
        (await store.DoctorPatientHistory(patientId, actor, ct)).Select(record => Map(record, includePrivate: false)).ToArray();

    public async Task<ClinicalDocumentDto> Upload(int appointmentId, string actor, string fileName, long declaredLength, Stream content, CancellationToken ct)
    {
        var visit = await store.AssignedAppointment(appointmentId, actor, ct) ?? throw Missing();
        if (visit.Status is not ("InProgress" or "Completed")) throw new ClinicalError(409, "The assigned visit must be in progress or completed.");
        var record = await store.DoctorRecord(appointmentId, actor, ct) ?? throw Missing();
        if (declaredLength is <= 0 or > MaximumDocumentBytes) throw new ClinicalError(400, "Files must be between 1 byte and 10 MB.");
        var safeName = Path.GetFileName(fileName.Trim());
        if (safeName.Length is 0 or > 255) throw new ClinicalError(400, "File name is invalid.");
        await using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await content.ReadAsync(chunk, ct)) != 0)
        {
            if (buffer.Length + read > declaredLength) throw new ClinicalError(400, "File exceeds the declared size.");
            buffer.Write(chunk, 0, read);
        }
        if (buffer.Length != declaredLength || buffer.Length > MaximumDocumentBytes) throw new ClinicalError(400, "File size is invalid.");
        var bytes = buffer.ToArray();
        var (type, _) = Inspect(bytes, safeName);
        var key = await files.SaveAsync(bytes, ct);
        var document = new ClinicalDocument
        {
            Id = Guid.NewGuid(),
            MedicalRecordId = record.Id,
            StorageKey = key,
            FileName = safeName,
            ContentType = type,
            Length = bytes.LongLength,
            Sha256 = Convert.ToHexString(SHA256.HashData(bytes)),
            Status = "Private",
            CreatedBy = actor,
            CreatedUtc = clock.GetUtcNow()
        };
        try
        {
            store.Add(document);
            await work.SaveChangesAsync(ct);
        }
        catch
        {
            await files.DeleteAsync(key, CancellationToken.None);
            throw;
        }
        return Map(document);
    }

    public async Task<ClinicalDocumentDto> ReleaseDocument(int appointmentId, Guid id, string actor, CancellationToken ct)
    {
        var record = await store.DoctorRecord(appointmentId, actor, ct) ?? throw Missing();
        if (record.Status != "Released") throw new ClinicalError(409, "Release the medical record before releasing attachments.");
        var document = record.Documents.SingleOrDefault(x => x.Id == id) ?? throw Missing();
        if (document.Status == "Withdrawn") throw new ClinicalError(409, "The document was withdrawn.");
        if (document.Status == "Released") return Map(document);
        document.Status = "Released"; document.ReleasedUtc = clock.GetUtcNow();
        await work.SaveChangesAsync(ct);
        return Map(document);
    }

    public async Task<ClinicalDocumentDto> Withdraw(int appointmentId, Guid id, string actor, CancellationToken ct)
    {
        var record = await store.DoctorRecord(appointmentId, actor, ct) ?? throw Missing();
        var doc = record.Documents.SingleOrDefault(d => d.Id == id) ?? throw Missing();
        doc.Status = "Withdrawn";
        await work.SaveChangesAsync(ct);
        return Map(doc);
    }

    public async Task<(Stream content, string contentType, string fileName)> Download(Guid id, string actor, bool patient, CancellationToken ct)
    {
        var document = patient
            ? await store.PatientDocument(id, actor, ct)
            : await store.DoctorDocument(id, actor, ct);
        if (document is null || patient && (document.Status != "Released" || document.MedicalRecord.Status != "Released")) throw Missing();
        return (await files.OpenReadAsync(document.StorageKey, ct), document.ContentType, document.FileName);
    }

    public async Task<IReadOnlyList<PrescriptionVersionDto>> PatientPrescriptionHistory(string actor, CancellationToken ct) =>
        (await store.PatientPrescriptions(actor, ct))
            .Where(record => record.Prescription != null)
            .SelectMany(record => record.Prescription!.Versions.Where(version => version.ReleasedUtc != null))
            .OrderByDescending(version => version.ReleasedUtc)
            .Select(Map)
            .ToArray();

    public async Task<PrescriptionVersionDto> SavePrescriptionDraft(int appointmentId, string actor, PrescriptionDraftInput input, CancellationToken ct)
    {
        var visit = await store.AssignedAppointment(appointmentId, actor, ct) ?? throw Missing();
        if (visit.Status is not ("InProgress" or "Completed")) throw new ClinicalError(409, "The assigned visit must be in progress or completed.");
        var record = await store.DoctorRecord(appointmentId, actor, ct) ?? throw Missing();
        if (record.Status != "Draft" && record.Prescription?.Versions.Any(v => v.Version > 1 && v.Status == "Draft") != true) throw new ClinicalError(409, "A prescription draft can only be edited before the medical record is finalized.");
        if (record.Status == "Draft") record.Version++; // Serialize prescription edits with record finalization.
        var values = ValidatePrescription(input);
        var now = clock.GetUtcNow();
        if (record.Prescription is null)
        {
            if (input.VersionId != 0 || input.ExpectedRevision != 0) throw Conflict();
            var root = new Prescription { MedicalRecordId = record.Id };
            var version = NewPrescriptionVersion(1, actor, values.instructions, values.items, now);
            root.Versions.Add(version); record.Prescription = root;
            await work.SaveChangesAsync(ct);
            return Map(version);
        }
        var current = record.Prescription.Versions.OrderByDescending(x => x.Version).First();
        if (current.Status != "Draft") throw new ClinicalError(409, "Create a superseding version before changing a finalized prescription.");
        EnsureVersion(current.Id, input.VersionId);
        EnsureVersion(current.Revision, input.ExpectedRevision);
        current.Instructions = values.instructions; current.Items.Clear();
        foreach (var item in values.items) current.Items.Add(ToEntity(item));
        current.Revision++; await work.SaveChangesAsync(ct);
        return Map(current);
    }

    public async Task<PrescriptionVersionDto> FinalizePrescription(int appointmentId, string actor, PrescriptionTransitionInput input, CancellationToken ct)
    {
        var current = await CurrentPrescription(appointmentId, actor, ct);
        EnsureVersion(current.Id, input.VersionId);
        EnsureVersion(current.Revision, input.ExpectedRevision);
        if (current.Status != "Draft" || current.Items.Count == 0) throw new ClinicalError(409, "Only a non-empty draft prescription can be finalized.");
        current.Status = "Finalized"; current.FinalizedUtc = clock.GetUtcNow(); current.Revision++;
        await work.SaveChangesAsync(ct); return Map(current);
    }

    public async Task<PrescriptionVersionDto> ReleasePrescription(int appointmentId, string actor, PrescriptionTransitionInput input, CancellationToken ct)
    {
        var visit = await store.AssignedAppointment(appointmentId, actor, ct) ?? throw Missing();
        if (visit.Status != "Completed") throw new ClinicalError(409, "Complete the consultation before releasing a prescription.");
        var record = await store.DoctorRecord(appointmentId, actor, ct) ?? throw Missing();
        var current = record.Prescription?.Versions.OrderByDescending(x => x.Version).FirstOrDefault() ?? throw Missing();
        EnsureVersion(current.Id, input.VersionId);
        EnsureVersion(current.Revision, input.ExpectedRevision);
        if (record.Status != "Released" || current.Status != "Finalized") throw new ClinicalError(409, "Release the medical record and finalize the prescription first.");
        foreach (var previous in record.Prescription!.Versions.Where(v => v.Id != current.Id && v.Status is "Released" or "Finalized"))
        {
            previous.Status = "Superseded";
            previous.Revision++;
        }
        current.Status = "Released"; current.ReleasedUtc = clock.GetUtcNow(); current.Revision++;
        await work.SaveChangesAsync(ct); return Map(current);
    }

    public async Task<PrescriptionVersionDto> SupersedePrescription(int appointmentId, string actor, PrescriptionTransitionInput input, CancellationToken ct)
    {
        var record = await store.DoctorRecord(appointmentId, actor, ct) ?? throw Missing();
        var root = record.Prescription ?? throw Missing();
        var current = root.Versions.OrderByDescending(x => x.Version).First();
        EnsureVersion(current.Id, input.VersionId);
        EnsureVersion(current.Revision, input.ExpectedRevision);
        if (current.Status is not ("Finalized" or "Released")) throw new ClinicalError(409, "Only a finalized or released prescription can be superseded.");
        current.Revision++;
        var next = NewPrescriptionVersion(current.Version + 1, actor, string.Empty, [], clock.GetUtcNow());
        root.Versions.Add(next);
        await work.SaveChangesAsync(ct); return Map(next);
    }

    public async Task<PrescriptionVersionDto> VoidPrescription(int appointmentId, string actor, PrescriptionTransitionInput input, CancellationToken ct)
    {
        var current = await CurrentPrescription(appointmentId, actor, ct);
        EnsureVersion(current.Id, input.VersionId);
        EnsureVersion(current.Revision, input.ExpectedRevision);
        if (current.Status is not ("Finalized" or "Released") || string.IsNullOrWhiteSpace(input.Reason) || input.Reason.Trim().Length > 1000)
            throw new ClinicalError(400, "A finalized prescription and a reason of up to 1000 characters are required.");
        current.Status = "Voided"; current.VoidReason = input.Reason.Trim(); current.Revision++;
        await work.SaveChangesAsync(ct); return Map(current);
    }

    public async Task<PrescriptionPrintDto> PrintablePrescription(int versionId, string actor, bool patient, CancellationToken ct)
    {
        var version = patient
            ? await store.PatientPrescriptionVersion(versionId, actor, ct)
            : await store.DoctorPrescriptionVersion(versionId, actor, ct);
        if (version is null || patient && version.ReleasedUtc is null) throw Missing();
        return new(await store.Parties(version.Prescription.MedicalRecord.AppointmentId, ct), Map(version));
    }

    private async Task<PrescriptionVersion> CurrentPrescription(int appointmentId, string actor, CancellationToken ct)
    {
        var visit = await store.AssignedAppointment(appointmentId, actor, ct) ?? throw Missing();
        if (visit.Status is not ("InProgress" or "Completed")) throw new ClinicalError(409, "The assigned visit must be in progress or completed.");
        var record = await store.DoctorRecord(appointmentId, actor, ct) ?? throw Missing();
        return record.Prescription?.Versions.OrderByDescending(x => x.Version).FirstOrDefault() ?? throw Missing();
    }

    private static PrescriptionVersion NewPrescriptionVersion(int version, string actor, string instructions, IReadOnlyList<PrescriptionItemInput> items, DateTimeOffset now)
    {
        var result = new PrescriptionVersion { Version = version, ActorId = actor, Instructions = instructions, CreatedUtc = now, Status = "Draft" };
        foreach (var item in items) result.Items.Add(ToEntity(item));
        return result;
    }

    private static PrescriptionItem ToEntity(PrescriptionItemInput input) => new()
    {
        MedicationName = Clean(input.MedicationName),
        Dosage = Clean(input.Dosage),
        Frequency = Clean(input.Frequency),
        Duration = Clean(input.Duration),
        Instructions = Clean(input.Instructions)
    };

    private static (string instructions, IReadOnlyList<PrescriptionItemInput> items) ValidatePrescription(PrescriptionDraftInput input)
    {
        var instructions = Clean(input.Instructions);
        if (instructions.Length == 0 || input.Items.Count is < 1 or > 20) throw new ClinicalError(400, "Enter prescription instructions and between 1 and 20 medications.");
        var items = input.Items.Select(item => new PrescriptionItemInput(Clean(item.MedicationName), Clean(item.Dosage), Clean(item.Frequency), Clean(item.Duration), Clean(item.Instructions))).ToArray();
        if (items.Any(x => x.MedicationName.Length == 0 || x.Dosage.Length == 0 || x.Frequency.Length == 0 || x.Duration.Length == 0 || x.Instructions.Length == 0))
            throw new ClinicalError(400, "Each medication needs a name, dosage, frequency, and usage instructions.");
        return (instructions, items);
    }

    private static (string symptoms, string diagnosis, string treatment) Normalize(string symptoms, string diagnosis, string treatment)
    {
        var result = (Clean(symptoms), Clean(diagnosis), Clean(treatment));
        if (result.Item1.Length == 0 || result.Item2.Length == 0 || result.Item3.Length == 0)
            throw new ClinicalError(400, "Symptoms, diagnosis, and treatment notes are required.");
        return result;
    }

    private static string Clean(string value) => value.Trim();
    private static ClinicalError Missing() => new(404, "Clinical resource not found.");
    private static ClinicalError Conflict() => new(409, "The clinical record changed. Refresh and review.");
    private static void EnsureVersion(int actual, int expected) { if (actual != expected) throw Conflict(); }

    private static (string type, string extension) Inspect(byte[] bytes, string fileName)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (ext == ".png" && DocumentFormat.Png(bytes)) return ("image/png", ext);
        if (ext is ".jpg" or ".jpeg" && DocumentFormat.Jpeg(bytes)) return ("image/jpeg", ext);
        if (ext == ".pdf" && DocumentFormat.Pdf(bytes)) return ("application/pdf", ext);
        throw new ClinicalError(400, "File content must match a PDF, JPEG, or PNG extension.");
    }

    private static MedicalRecordDto Map(MedicalRecord record, bool includePrivate)
    {
        var amendments = record.Amendments.OrderBy(x => x.Version).Select(x => new MedicalRecordAmendmentDto(x.Version, x.Reason, x.Symptoms, x.Diagnosis, x.TreatmentNotes, x.CreatedUtc)).ToArray();
        var documents = record.Documents.Where(x => includePrivate || x.Status == "Released").OrderBy(x => x.CreatedUtc).Select(Map).ToArray();
        var prescriptions = (record.Prescription?.Versions ?? []).Where(x => includePrivate || x.ReleasedUtc != null).OrderBy(x => x.Version).Select(Map).ToArray();
        return new(record.Id, record.AppointmentId, record.PatientId, record.DoctorId, record.Symptoms, record.Diagnosis,
            record.TreatmentNotes, includePrivate ? record.ClinicalNotes : null, record.AllergyStatus, record.Allergies, record.MedicalHistory, record.FollowUpUntil, record.Status, record.Version, record.CreatedUtc, record.UpdatedUtc, record.FinalizedUtc,
            record.ReleasedUtc, amendments, documents, prescriptions);
    }

    private static ClinicalDocumentDto Map(ClinicalDocument document) => new(document.Id, document.FileName, document.ContentType, document.Length, document.Status, document.CreatedUtc, document.ReleasedUtc);
    private static PrescriptionVersionDto Map(PrescriptionVersion version) => new(version.Id, version.Version, version.Revision, version.Status, version.Instructions,
        version.VoidReason, version.CreatedUtc, version.FinalizedUtc, version.ReleasedUtc,
        version.Items.OrderBy(x => x.Id).Select(x => new PrescriptionItemDto(x.MedicationName, x.Dosage, x.Frequency, x.Duration, x.Instructions)).ToArray());
}
