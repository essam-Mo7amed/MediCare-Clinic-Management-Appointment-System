using DepiProject.Model;
using MediCare.Services.Clinical;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Clinical;

internal static class ClinicalModel
{
    internal static void Configure(ModelBuilder model)
    {
        model.Entity<MediCare.Data.Booking.BookingRecord>().HasOne<MedicalRecord>().WithMany()
            .HasForeignKey(b => b.RecommendationRecordId).OnDelete(DeleteBehavior.Restrict);
        var record = model.Entity<MedicalRecord>();
        record.Property<string>("AllergyStatus").IsRequired().HasMaxLength(12).HasDefaultValue("Unknown");
        record.Property<string>("Allergies").HasMaxLength(2000);
        record.Property<string>("MedicalHistory").HasMaxLength(12000);
        record.Property<string>("ClinicalNotes").HasMaxLength(12000);
        record.Property<DateTimeOffset?>("FollowUpUntil");
        record.HasKey(x => x.Id);
        record.HasIndex(x => x.AppointmentId).IsUnique();
        record.HasIndex(x => new { x.PatientId, x.Status, x.CreatedUtc });
        record.Property(x => x.Symptoms).HasMaxLength(12000).IsRequired();
        record.Property(x => x.Diagnosis).HasMaxLength(12000).IsRequired();
        record.Property(x => x.TreatmentNotes).HasMaxLength(12000).IsRequired();
        record.Property(x => x.Status).HasMaxLength(20).IsRequired();
        record.Property(x => x.Version).IsConcurrencyToken();
        record.ToTable("MedicalRecords", table => table.HasCheckConstraint(
            "CK_MedicalRecords_State",
            "[Version]>0 AND [Status] IN ('Draft','Finalized','Released')"
        ));
        record.HasOne<Appointment>().WithOne().HasForeignKey<MedicalRecord>(x => x.AppointmentId).OnDelete(DeleteBehavior.Restrict);
        record.HasOne<Doctor>().WithMany().HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.Restrict);
        record.HasOne<Patient>().WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.Restrict);

        var amendment = model.Entity<MedicalRecordAmendment>();
        amendment.HasKey(x => new { x.MedicalRecordId, x.Version });
        amendment.Property(x => x.ActorId).HasMaxLength(450).IsRequired();
        amendment.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        amendment.Property(x => x.Symptoms).HasMaxLength(12000).IsRequired();
        amendment.Property(x => x.Diagnosis).HasMaxLength(12000).IsRequired();
        amendment.Property(x => x.TreatmentNotes).HasMaxLength(12000).IsRequired();
        amendment.HasOne(x => x.MedicalRecord).WithMany(x => x.Amendments).HasForeignKey(x => x.MedicalRecordId).OnDelete(DeleteBehavior.Restrict);

        var prescription = model.Entity<Prescription>();
        prescription.HasKey(x => x.Id);
        prescription.HasIndex(x => x.MedicalRecordId).IsUnique();
        prescription.HasOne(x => x.MedicalRecord).WithOne(x => x.Prescription).HasForeignKey<Prescription>(x => x.MedicalRecordId).OnDelete(DeleteBehavior.Restrict);

        var version = model.Entity<PrescriptionVersion>();
        version.HasKey(x => x.Id);
        version.HasIndex(x => new { x.PrescriptionId, x.Version }).IsUnique();
        version.Property(x => x.Status).HasMaxLength(20).IsRequired();
        version.Property(x => x.Instructions).HasMaxLength(4000).IsRequired();
        version.Property(x => x.ActorId).HasMaxLength(450).IsRequired();
        version.Property(x => x.VoidReason).HasMaxLength(1000);
        version.Property(x => x.Revision).IsConcurrencyToken();
        version.HasOne(x => x.Prescription).WithMany(x => x.Versions).HasForeignKey(x => x.PrescriptionId).OnDelete(DeleteBehavior.Restrict);
        version.ToTable("PrescriptionVersions", table => table.HasCheckConstraint(
            "CK_PrescriptionVersions_State",
            "[Version]>0 AND [Revision]>0 AND [Status] IN ('Draft','Finalized','Released','Superseded','Voided')"
        ));

        var item = model.Entity<PrescriptionItem>();
        item.Property(x => x.Duration).HasMaxLength(120);
        item.HasKey(x => x.Id);
        item.Property(x => x.MedicationName).HasMaxLength(150).IsRequired();
        item.Property(x => x.Dosage).HasMaxLength(100).IsRequired();
        item.Property(x => x.Frequency).HasMaxLength(120).IsRequired();
        item.Property(x => x.Instructions).HasMaxLength(1000).IsRequired();
        item.HasOne(x => x.PrescriptionVersion).WithMany(x => x.Items).HasForeignKey(x => x.PrescriptionVersionId).OnDelete(DeleteBehavior.Cascade);

        var document = model.Entity<ClinicalDocument>();
        document.Property(x => x.Status).IsConcurrencyToken();
        document.HasKey(x => x.Id);
        document.Property(x => x.StorageKey).HasMaxLength(32).IsRequired();
        document.HasIndex(x => x.StorageKey).IsUnique();
        document.Property(x => x.FileName).HasMaxLength(255).IsRequired();
        document.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
        document.Property(x => x.Sha256).HasMaxLength(64).IsRequired();
        document.Property(x => x.Status).HasMaxLength(20).IsRequired();
        document.Property(x => x.CreatedBy).HasMaxLength(450).IsRequired();
        document.HasOne(x => x.MedicalRecord).WithMany(x => x.Documents).HasForeignKey(x => x.MedicalRecordId).OnDelete(DeleteBehavior.Restrict);
        document.ToTable("ClinicalDocuments", table => table.HasCheckConstraint(
            "CK_ClinicalDocuments_Metadata",
            "[Length]>0 AND [Status] IN ('Private','Released','Withdrawn')"
        ));
    }
}
