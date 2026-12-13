using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.Clinical;

public sealed class ClinicalError(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}

public sealed record MedicalRecordInput(
    int ExpectedVersion,
    [Required, StringLength(12000)] string Symptoms,
    [Required, StringLength(12000)] string Diagnosis,
    [Required, StringLength(12000)] string TreatmentNotes
);

public sealed record MedicalRecordAmendmentInput(
    int ExpectedVersion,
    [Required, StringLength(1000)] string Reason,
    [Required, StringLength(12000)] string Symptoms,
    [Required, StringLength(12000)] string Diagnosis,
    [Required, StringLength(12000)] string TreatmentNotes
);

public sealed record PrescriptionItemInput(
    [Required, StringLength(150)] string MedicationName,
    [Required, StringLength(100)] string Dosage,
    [Required, StringLength(120)] string Frequency,
    [Required, StringLength(1000)] string Instructions
);

public sealed record PrescriptionDraftInput(
    int VersionId,
    int ExpectedRevision,
    [Required, StringLength(4000)] string Instructions,
    [Required, MinLength(1), MaxLength(20)] IReadOnlyList<PrescriptionItemInput> Items
);

public sealed record PrescriptionTransitionInput(int VersionId, int ExpectedRevision, string? Reason = null);
public sealed record MedicalRecordTransitionInput(int ExpectedVersion);

public sealed record MedicalRecordAmendmentDto(
    int Version,
    string Reason,
    string Symptoms,
    string Diagnosis,
    string TreatmentNotes,
    DateTimeOffset CreatedUtc
);

public sealed record ClinicalDocumentDto(
    Guid Id,
    string FileName,
    string ContentType,
    long Length,
    string Status,
    DateTimeOffset CreatedUtc,
    DateTimeOffset? ReleasedUtc
);

public sealed record PrescriptionItemDto(
    string MedicationName,
    string Dosage,
    string Frequency,
    string Instructions
);

public sealed record PrescriptionVersionDto(
    int Id,
    int Version,
    int Revision,
    string Status,
    string Instructions,
    string? VoidReason,
    DateTimeOffset CreatedUtc,
    DateTimeOffset? FinalizedUtc,
    DateTimeOffset? ReleasedUtc,
    IReadOnlyList<PrescriptionItemDto> Items,
    string? PatientName = null,
    string? DoctorName = null
);

public sealed record MedicalRecordDto(
    int Id,
    int AppointmentId,
    int PatientId,
    int DoctorId,
    string Symptoms,
    string Diagnosis,
    string TreatmentNotes,
    string Status,
    int Version,
    DateTimeOffset CreatedUtc,
    DateTimeOffset UpdatedUtc,
    DateTimeOffset? FinalizedUtc,
    DateTimeOffset? ReleasedUtc,
    IReadOnlyList<MedicalRecordAmendmentDto> Amendments,
    IReadOnlyList<ClinicalDocumentDto> Documents,
    IReadOnlyList<PrescriptionVersionDto> Prescriptions
);

public interface IClinicalStore
{
    Task<int?> Resolve(Guid reference, string actor, CancellationToken ct);
    Task<ClinicalVisit?> AssignedAppointment(int appointmentId, string actor, CancellationToken ct);
    Task<MedicalRecord?> DoctorRecord(int appointmentId, string actor, CancellationToken ct);
    Task<MedicalRecord?> PatientRecord(int appointmentId, string actor, CancellationToken ct);
    Task<IReadOnlyList<MedicalRecord>> PatientRecords(string actor, CancellationToken ct);
    Task<IReadOnlyList<MedicalRecord>> DoctorPatientHistory(int patientId, string actor, CancellationToken ct);
    Task<IReadOnlyList<MedicalRecord>> PatientPrescriptions(string actor, CancellationToken ct);
    Task<PrescriptionVersion?> DoctorPrescriptionVersion(int versionId, string actor, CancellationToken ct);
    Task<PrescriptionVersion?> PatientPrescriptionVersion(int versionId, string actor, CancellationToken ct);
    Task<(string PatientName, string DoctorName)?> PrescriptionParties(int versionId, CancellationToken ct);
    Task<ClinicalDocument?> DoctorDocument(Guid id, string actor, CancellationToken ct);
    Task<ClinicalDocument?> PatientDocument(Guid id, string actor, CancellationToken ct);
    void Add(MedicalRecord record);
    void Add(ClinicalDocument document);
}

public interface IClinicalFileStore
{
    Task<string> SaveAsync(byte[] content, CancellationToken ct);
    Task<Stream> OpenReadAsync(string key, CancellationToken ct);
    Task DeleteAsync(string key, CancellationToken ct);
}
