using DepiProject.Model;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Notifications;

public sealed class NotificationRecord
{
    public Guid Id { get; set; }
    public string RecipientUserId { get; set; } = null!;
    public string SourceKey { get; set; } = null!;
    public string Type { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string Message { get; set; } = null!;
    public Guid? AppointmentReference { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public bool IsRead { get; set; }
    public DateTimeOffset? ReadUtc { get; set; }
    public string EmailStatus { get; set; } = "Pending";
    public string SmsStatus { get; set; } = "Pending";
    public int DeliveryAttempts { get; set; }
    public string? LastError { get; set; }
}

public sealed class EventDispatch
{
    public string SourceKey { get; set; } = null!;
    public string Status { get; set; } = "Pending";
    public int Attempts { get; set; }
    public DateTimeOffset NextAttemptUtc { get; set; }
    public string? LastError { get; set; }
    public DateTimeOffset? ProcessedUtc { get; set; }
}

internal static class NotificationModel
{
    internal static void Configure(ModelBuilder model)
    {
        var n = model.Entity<NotificationRecord>();
        n.ToTable(
            "Notifications",
            t =>
                t.HasCheckConstraint(
                    "CK_Notifications_Delivery",
                    "[DeliveryAttempts] >= 0 AND [EmailStatus] IN ('NotApplicable','Pending','Sent','Skipped','Failed') AND [SmsStatus] IN ('NotApplicable','Pending','Sent','Skipped','Failed')"
                )
        );
        n.HasKey(x => x.Id);
        n.Property(x => x.RecipientUserId).HasMaxLength(450).IsRequired();
        n.Property(x => x.SourceKey).HasMaxLength(120).IsRequired();
        n.Property(x => x.Type).HasMaxLength(40).IsRequired();
        n.Property(x => x.Title).HasMaxLength(160).IsRequired();
        n.Property(x => x.Message).HasMaxLength(600).IsRequired();
        n.Property(x => x.EmailStatus).HasMaxLength(20).IsRequired();
        n.Property(x => x.SmsStatus).HasMaxLength(20).IsRequired();
        n.Property(x => x.LastError).HasMaxLength(300);
        n.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.RecipientUserId)
            .OnDelete(DeleteBehavior.Restrict);
        n.HasIndex(x => new { x.RecipientUserId, x.SourceKey }).IsUnique();
        n.HasIndex(x => new { x.RecipientUserId, x.IsRead, x.CreatedUtc });
        n.HasIndex(x => x.CreatedUtc);

        var d = model.Entity<EventDispatch>();
        d.ToTable(
            "EventDispatches",
            t =>
                t.HasCheckConstraint(
                    "CK_EventDispatches_Status",
                    "[Attempts] >= 0 AND [Status] IN ('Pending','Completed','Failed')"
                )
        );
        d.HasKey(x => x.SourceKey);
        d.Property(x => x.SourceKey).HasMaxLength(120).IsRequired();
        d.Property(x => x.Status).HasMaxLength(20).IsRequired();
        d.Property(x => x.LastError).HasMaxLength(300);
    }
}
