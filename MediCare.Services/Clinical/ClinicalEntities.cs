namespace MediCare.Services.Clinical;

public sealed class ClinicalVisit(int appointmentId, int doctorId, int patientId, string status)
{
    public int AppointmentId { get; } = appointmentId;
    public int DoctorId { get; } = doctorId;
    public int PatientId { get; } = patientId;
    public string Status { get; } = status;
}

public sealed class MedicalRecord
{
    public int Id { get; set; }
    public int AppointmentId { get; set; }
    public int DoctorId { get; set; }
    public int PatientId { get; set; }
    public string Symptoms { get; set; } = null!;
    public string Diagnosis { get; set; } = null!;
    public string TreatmentNotes { get; set; } = null!;
    public string? ClinicalNotes { get; set; }
    public string AllergyStatus { get; set; } = "Unknown";
    public string? Allergies { get; set; }
    public string? MedicalHistory { get; set; }
    public DateTimeOffset? FollowUpUntil { get; set; }
    public string Status { get; set; } = "Draft";
    public int Version { get; set; } = 1;
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }
    public DateTimeOffset? FinalizedUtc { get; set; }
    public DateTimeOffset? ReleasedUtc { get; set; }
    public ICollection<MedicalRecordAmendment> Amendments { get; set; } = [];
    public ICollection<ClinicalDocument> Documents { get; set; } = [];
    public Prescription? Prescription { get; set; }
}

public sealed class MedicalRecordAmendment
{
    public int MedicalRecordId { get; set; }
    public MedicalRecord MedicalRecord { get; set; } = null!;
    public int Version { get; set; }
    public string ActorId { get; set; } = null!;
    public string Reason { get; set; } = null!;
    public string Symptoms { get; set; } = null!;
    public string Diagnosis { get; set; } = null!;
    public string TreatmentNotes { get; set; } = null!;
    public DateTimeOffset CreatedUtc { get; set; }
}

public sealed class Prescription
{
    public int Id { get; set; }
    public int MedicalRecordId { get; set; }
    public MedicalRecord MedicalRecord { get; set; } = null!;
    public ICollection<PrescriptionVersion> Versions { get; set; } = [];
}

public sealed class PrescriptionVersion
{
    public int Id { get; set; }
    public int PrescriptionId { get; set; }
    public Prescription Prescription { get; set; } = null!;
    public int Version { get; set; }
    public string Status { get; set; } = "Draft";
    public string Instructions { get; set; } = null!;
    public string ActorId { get; set; } = null!;
    public string? VoidReason { get; set; }
    public int Revision { get; set; } = 1;
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset? FinalizedUtc { get; set; }
    public DateTimeOffset? ReleasedUtc { get; set; }
    public ICollection<PrescriptionItem> Items { get; set; } = [];
}

public sealed class PrescriptionItem
{
    public int Id { get; set; }
    public int PrescriptionVersionId { get; set; }
    public PrescriptionVersion PrescriptionVersion { get; set; } = null!;
    public string MedicationName { get; set; } = null!;
    public string Dosage { get; set; } = null!;
    public string? Duration { get; set; }
    public string Frequency { get; set; } = null!;
    public string Instructions { get; set; } = null!;
}

public sealed class ClinicalDocument
{
    public Guid Id { get; set; }
    public int MedicalRecordId { get; set; }
    public MedicalRecord MedicalRecord { get; set; } = null!;
    public string StorageKey { get; set; } = null!;
    public string FileName { get; set; } = null!;
    public string ContentType { get; set; } = null!;
    public long Length { get; set; }
    public string Sha256 { get; set; } = null!;
    public string Status { get; set; } = "Private";
    public string CreatedBy { get; set; } = null!;
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset? ReleasedUtc { get; set; }
}
