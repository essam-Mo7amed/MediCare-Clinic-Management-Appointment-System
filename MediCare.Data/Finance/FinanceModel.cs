using MediCare.Data.Booking;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Finance;

public sealed class PaymentTransaction
{
    public Guid Id { get; set; }
    public int AppointmentId { get; set; }
    public BookingRecord Booking { get; set; } = null!;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = null!;
    public string Method { get; set; } = null!;
    public string ActorId { get; set; } = null!;
    public Guid IdempotencyKey { get; set; }
    public string Fingerprint { get; set; } = null!;
    public string? Note { get; set; }
    public DateTimeOffset RecordedUtc { get; set; }
}

internal static class FinanceModel
{
    internal static void Configure(ModelBuilder model)
    {
        var p = model.Entity<PaymentTransaction>();
        p.ToTable(
            "PaymentTransactions",
            t =>
                t.HasCheckConstraint(
                    "CK_PaymentTransactions_Valid",
                    "[Amount] > 0 AND [Currency] = 'EGP' AND [Method] IN ('Cash','Card','BankTransfer')"
                )
        );
        p.HasKey(x => x.Id);
        p.HasOne(x => x.Booking)
            .WithMany()
            .HasForeignKey(x => x.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);
        p.Property(x => x.Amount).HasPrecision(12, 2);
        p.Property(x => x.Currency).HasMaxLength(3);
        p.Property(x => x.Method).HasMaxLength(20);
        p.Property(x => x.ActorId).HasMaxLength(450);
        p.Property(x => x.Fingerprint).HasMaxLength(64);
        p.Property(x => x.Note).HasMaxLength(200);
        p.HasIndex(x => new { x.ActorId, x.IdempotencyKey }).IsUnique();
        p.HasIndex(x => new { x.AppointmentId, x.RecordedUtc });
        p.HasIndex(x => x.RecordedUtc);
    }
}
