using DepiProject.Model;
using MediCare.Data.Booking;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Operations;

public sealed class DoctorLeave
{
    public Guid Id { get; set; }
    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;
    public DateTimeOffset StartUtc { get; set; }
    public DateTimeOffset EndUtc { get; set; }
    public string TimeZoneId { get; set; } = null!;
    public string Reason { get; set; } = null!;
    public string State { get; set; } = null!;
    public int Version { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
}

public sealed class LeaveDecisionEntry
{
    public Guid LeaveId { get; set; }
    public int Version { get; set; }
    public string Actor { get; set; } = null!;
    public string State { get; set; } = null!;
    public string Reason { get; set; } = null!;
    public DateTimeOffset At { get; set; }
}

public sealed class LeaveContact
{
    public int AppointmentId { get; set; }
    public BookingRecord Original { get; set; } = null!;
    public Guid LeaveId { get; set; }
    public string State { get; set; } = "Pending";
    public int Version { get; set; } = 1;
    public int? ReplacementId { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset? ResolvedUtc { get; set; }
}

public sealed class ContactAttempt
{
    public int AppointmentId { get; set; }
    public int Version { get; set; }
    public Guid OperationKey { get; set; }
    public string Actor { get; set; } = null!;
    public string Outcome { get; set; } = null!;
    public string Channel { get; set; } = null!;
    public string? Notes { get; set; }
    public DateTimeOffset At { get; set; }
    public string Fingerprint { get; set; } = null!;
}

internal static class LeaveModel
{
    public static void Configure(ModelBuilder m)
    {
        var l = m.Entity<DoctorLeave>();
        l.ToTable(
            "DoctorLeaves",
            t =>
                t.HasCheckConstraint(
                    "CK_DoctorLeaves_Interval",
                    "StartUtc < EndUtc AND Version > 0 AND State IN ('Pending','Approved','Rejected','Withdrawn')"
                )
        );
        l.HasIndex(x => new
        {
            x.DoctorId,
            x.State,
            x.StartUtc,
            x.EndUtc,
        });
        l.Property(x => x.Version).IsConcurrencyToken();
        l.Property(x => x.Reason).HasMaxLength(500);
        l.Property(x => x.TimeZoneId).HasMaxLength(100);
        l.Property(x => x.State).HasMaxLength(20);

        l.HasOne(x => x.Doctor)
            .WithMany()
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);
        var d = m.Entity<LeaveDecisionEntry>();
        d.ToTable("LeaveDecisions");
        d.HasKey(x => new { x.LeaveId, x.Version });
        d.HasOne<DoctorLeave>()
            .WithMany()
            .HasForeignKey(x => x.LeaveId)
            .OnDelete(DeleteBehavior.Restrict);
        d.Property(x => x.Reason).HasMaxLength(500);
        d.Property(x => x.Actor).HasMaxLength(450);
        d.Property(x => x.State).HasMaxLength(20);
        var c = m.Entity<LeaveContact>();
        c.ToTable("LeaveContacts");
        c.HasKey(x => x.AppointmentId);
        c.HasOne(x => x.Original)
            .WithMany()
            .HasForeignKey(x => x.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);
        c.HasOne<DoctorLeave>()
            .WithMany()
            .HasForeignKey(x => x.LeaveId)
            .OnDelete(DeleteBehavior.Restrict);
        c.HasOne<BookingRecord>()
            .WithMany()
            .HasForeignKey(x => x.ReplacementId)
            .OnDelete(DeleteBehavior.Restrict);
        c.HasIndex(x => x.ReplacementId).IsUnique();
        c.Property(x => x.Version).IsConcurrencyToken();
        c.Property(x => x.State).HasMaxLength(30);
        var a = m.Entity<ContactAttempt>();
        a.ToTable("ContactAttempts");
        a.HasKey(x => new { x.AppointmentId, x.Version });
        a.HasOne<LeaveContact>()
            .WithMany()
            .HasForeignKey(x => x.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);
        a.HasIndex(x => new { x.AppointmentId, x.OperationKey }).IsUnique();
        a.Property(x => x.Notes).HasMaxLength(500);
        a.Property(x => x.Channel).HasMaxLength(40);
        a.Property(x => x.Outcome).HasMaxLength(30);
        a.Property(x => x.Actor).HasMaxLength(450);
        a.Property(x => x.Fingerprint).HasMaxLength(64);
    }
}
