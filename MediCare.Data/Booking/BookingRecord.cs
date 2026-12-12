using DepiProject.Model;
using MediCare.Data.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Booking;

public sealed class BookingRecord
{
    public int AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;
    public int? RecommendationRecordId { get; set; }
    public Guid Reference { get; set; }
    public int DoctorId { get; set; }
    public int TypeId { get; set; }
    public string ActorId { get; set; } = null!;
    public Guid IdempotencyKey { get; set; }
    public string Fingerprint { get; set; } = null!;
    public string TermsVersion { get; set; } = null!;
    public string TypeName { get; set; } = null!;
    public decimal Fee { get; set; }
    public string Currency { get; set; } = null!;
    public int DurationMinutes { get; set; }
    public string PolicyJson { get; set; } = null!;
    public int Version { get; set; }
}

public sealed class BookingEvent
{
    public int AppointmentId { get; set; }
    public BookingRecord Booking { get; set; } = null!;
    public int Version { get; set; }
    public string Kind { get; set; } = null!;
    public DateTimeOffset CreatedUtc { get; set; }
    public int PatientId { get; set; }
    public int DoctorId { get; set; }
}

internal static class BookingModel
{
    internal static void Configure(ModelBuilder model)
    {
        var b = model.Entity<BookingRecord>();
        b.HasKey(x => x.AppointmentId);
        b.HasOne(x => x.Appointment).WithOne().HasForeignKey<BookingRecord>(x => x.AppointmentId);
        b.HasOne<DoctorOffering>()
            .WithMany()
            .HasForeignKey(x => new { x.DoctorId, x.TypeId })
            .OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.Reference).IsUnique();
        b.Property(x => x.ActorId).HasMaxLength(450);
        b.HasIndex(x => new { x.ActorId, x.IdempotencyKey }).IsUnique();
        b.Property(x => x.Fingerprint).HasMaxLength(64);
        b.Property(x => x.TermsVersion).HasMaxLength(64);
        b.Property(x => x.TypeName).HasMaxLength(40);
        b.Property(x => x.Currency).HasMaxLength(3);
        b.Property(x => x.Fee).HasPrecision(12, 2);
        b.Property(x => x.Version).IsConcurrencyToken();
        b.ToTable(
            "BookingRecords",
            t =>
                t.HasCheckConstraint(
                    "CK_BookingRecords_Terms",
                    "[Fee]>=0 AND [DurationMinutes]>0 AND [Version]>0 AND ISJSON([PolicyJson])=1"
                )
        );
        model.Entity<Appointment>().HasIndex(x => x.PatientId);
        model
            .Entity<Appointment>()
            .HasIndex(x => new
            {
                x.PatientId,
                x.StartUtc,
                x.EndUtc,
            });
        var h = model.Entity<AppointmentChange>();
        h.ToTable("AppointmentChanges", t => t.HasCheckConstraint("CK_AppointmentChanges_Version","[Version] >= 2 AND ISJSON([BeforeJson])=1 AND ISJSON([AfterJson])=1"));
        h.HasKey(x => new {x.AppointmentId,x.Version});
        h.HasOne<BookingRecord>().WithMany().HasForeignKey(x => x.AppointmentId).OnDelete(DeleteBehavior.Restrict);
        h.Property(x=>x.ActorId).HasMaxLength(450);
        h.HasIndex(x=>new {x.ActorId,x.Key}).IsUnique();
        h.Property(x=>x.Operation).HasMaxLength(30);
        h.Property(x=>x.Fingerprint).HasMaxLength(64);
        h.Property(x=>x.Reason).HasMaxLength(500);
        var e = model.Entity<BookingEvent>();
        e.ToTable("BookingEvents");
        e.HasKey(x => new { x.AppointmentId, x.Version });
        e.HasOne(x => x.Booking).WithMany().HasForeignKey(x => x.AppointmentId);
        e.Property(x => x.Kind).HasMaxLength(50);
    }
}
