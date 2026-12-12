using System.Data;
using System.Text.Json.Serialization;
using MediCare.Services.Booking;
using MediCare.Services.Persistence;

namespace MediCare.Services.Finance;

public sealed record ChargeSummary(
    int AppointmentId,
    Guid Reference,
    int PatientId,
    string PatientName,
    int DoctorId,
    string DoctorName,
    string TypeName,
    DateTime LocalStart,
    DateTimeOffset? CompletedUtc,
    decimal Fee,
    string Currency,
    decimal TotalPaid,
    decimal OutstandingBalance,
    string PaymentStatus
);

public sealed record PaymentEntry(
    Guid Id,
    decimal Amount,
    string Currency,
    string Method,
    DateTimeOffset RecordedUtc,
    string RecordedBy,
    string? Note
);

public sealed record ChargeDetail(ChargeSummary Charge, IReadOnlyList<PaymentEntry> Payments);

public sealed record PatientFinanceOverview(
    decimal TotalCharged,
    decimal TotalPaid,
    decimal TotalOutstanding,
    string Currency,
    IReadOnlyList<ChargeDetail> Charges
);

public sealed record PaymentHistoryItem(
    Guid Id,
    Guid AppointmentReference,
    string PatientName,
    string DoctorName,
    decimal Amount,
    string Currency,
    string Method,
    DateTimeOffset RecordedUtc,
    string RecordedBy,
    string? Note
);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record RecordPaymentRequest(
    decimal Amount,
    string Method,
    Guid IdempotencyKey,
    string? Note
);

public sealed record RecordPaymentResult(PaymentEntry Payment, ChargeSummary Charge);

public interface IFinanceStore
{
    Task<int?> AppointmentIdByReference(Guid reference, CancellationToken ct);
    Task LockCharge(int appointmentId, CancellationToken ct);
    Task<ChargeSummary?> Charge(Guid reference, string? patientUserId, CancellationToken ct);
    Task<IReadOnlyList<ChargeSummary>> Charges(
        string? status,
        string? q,
        DateTime? fromLocal,
        DateTime? untilLocal,
        int page,
        CancellationToken ct
    );
    Task<IReadOnlyList<PaymentEntry>> PaymentsFor(int appointmentId, CancellationToken ct);
    Task<IReadOnlyList<ChargeDetail>> PatientCharges(string patientUserId, CancellationToken ct);
    Task<IReadOnlyList<PaymentHistoryItem>> PaymentHistory(
        DateTimeOffset? fromUtc,
        DateTimeOffset? untilUtc,
        string? method,
        string? q,
        int page,
        CancellationToken ct
    );
    Task<bool> StaffCanRecord(string actorId, CancellationToken ct);
    Task<RecordPaymentResult?> Replay(
        int appointmentId,
        string actorId,
        Guid key,
        string fingerprint,
        CancellationToken ct
    );
    Task<PaymentEntry> InsertPayment(
        int appointmentId,
        decimal amount,
        string currency,
        string method,
        string actorId,
        Guid key,
        string fingerprint,
        string? note,
        DateTimeOffset recordedUtc,
        CancellationToken ct
    );
}

public sealed class FinanceService(IFinanceStore store, IUnitOfWork work, TimeProvider clock)
{
    public static string ComputeStatus(decimal fee, decimal paid) =>
        paid >= fee ? "Paid" : paid > 0m ? "PartiallyPaid" : "Unpaid";

    public Task<IReadOnlyList<ChargeSummary>> GetCharges(
        string? status,
        string? q,
        DateOnly? from,
        DateOnly? until,
        int page,
        CancellationToken ct
    )
    {
        if (page is < 1 or > 1000000)
            throw new BookingError(400, "Invalid page.");
        if (status is not null and not ("" or "Unpaid" or "PartiallyPaid" or "Paid"))
            throw new BookingError(400, "Invalid payment status filter.");
        DateTime? fromLocal = from?.ToDateTime(TimeOnly.MinValue);
        DateTime? untilLocal = until?.AddDays(1).ToDateTime(TimeOnly.MinValue);
        return store.Charges(
            string.IsNullOrWhiteSpace(status) ? null : status,
            string.IsNullOrWhiteSpace(q) ? null : q.Trim(),
            fromLocal,
            untilLocal,
            page,
            ct
        );
    }

    public async Task<ChargeDetail> GetChargeDetail(
        Guid reference,
        string? patientUserId,
        CancellationToken ct
    )
    {
        var charge =
            await store.Charge(reference, patientUserId, ct)
            ?? throw new BookingError(404, "Eligible appointment charge not found.");
        var payments = await store.PaymentsFor(charge.AppointmentId, ct);
        return new(charge, payments);
    }

    public async Task<PatientFinanceOverview> GetPatientFinance(
        string patientUserId,
        CancellationToken ct
    )
    {
        var charges = await store.PatientCharges(patientUserId, ct);
        var charged = charges.Sum(x => x.Charge.Fee);
        var paid = charges.Sum(x => x.Charge.TotalPaid);
        var outstanding = charges.Sum(x => x.Charge.OutstandingBalance);
        var currency = charges.FirstOrDefault()?.Charge.Currency ?? "EGP";
        return new(charged, paid, outstanding, currency, charges);
    }

    public Task<IReadOnlyList<PaymentHistoryItem>> GetPaymentHistory(
        DateTimeOffset? fromUtc,
        DateTimeOffset? untilUtc,
        string? method,
        string? q,
        int page,
        CancellationToken ct
    )
    {
        if (page is < 1 or > 1000000)
            throw new BookingError(400, "Invalid page.");
        if (method is not null and not ("" or "Cash" or "Card" or "BankTransfer"))
            throw new BookingError(400, "Invalid payment method filter.");
        return store.PaymentHistory(
            fromUtc,
            untilUtc,
            string.IsNullOrWhiteSpace(method) ? null : method,
            string.IsNullOrWhiteSpace(q) ? null : q.Trim(),
            page,
            ct
        );
    }

    public async Task<RecordPaymentResult> RecordPayment(
        Guid reference,
        string actorId,
        RecordPaymentRequest input,
        CancellationToken ct
    )
    {
        if (
            input.IdempotencyKey == Guid.Empty
            || input.Amount <= 0m
            || decimal.Round(input.Amount, 2) != input.Amount
            || input.Method is not ("Cash" or "Card" or "BankTransfer")
            || input.Note?.Length > 200
        )
            throw new BookingError(
                400,
                "Supply a positive EGP amount (up to 2 decimals), Cash/Card/BankTransfer method, and idempotency key."
            );

        var note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();
        var fingerprint = AppointmentFactory.Hash(
            new { reference, input.Amount, input.Method, note }
        );
        var appointmentId =
            await store.AppointmentIdByReference(reference, ct)
            ?? throw new BookingError(404, "Appointment not found.");

        RecordPaymentResult? result = null;
        await work.ExecuteInTransactionAsync(
            async token =>
            {
                await store.LockCharge(appointmentId, token);
                if (!await store.StaffCanRecord(actorId, token))
                    throw new BookingError(
                        403,
                        "An active receptionist or manager account is required."
                    );

                if (
                    await store.Replay(appointmentId, actorId, input.IdempotencyKey, fingerprint, token)
                    is { } replay
                )
                {
                    result = replay;
                    return;
                }

                var charge =
                    await store.Charge(reference, null, token)
                    ?? throw new BookingError(
                        409,
                        "Only completed appointments with saved booking terms can be billed."
                    );

                if (charge.Currency != "EGP")
                    throw new BookingError(409, "Unsupported billing currency.");
                if (charge.OutstandingBalance <= 0m || input.Amount > charge.OutstandingBalance)
                    throw new BookingError(
                        409,
                        "Payment exceeds the remaining outstanding balance."
                    );

                var payment = await store.InsertPayment(
                    appointmentId,
                    input.Amount,
                    charge.Currency,
                    input.Method,
                    actorId,
                    input.IdempotencyKey,
                    fingerprint,
                    note,
                    clock.GetUtcNow(),
                    token
                );
                await work.SaveChangesAsync(token);

                var newPaid = charge.TotalPaid + input.Amount;
                var newOutstanding = Math.Max(0m, charge.Fee - newPaid);
                var updatedCharge = charge with
                {
                    TotalPaid = newPaid,
                    OutstandingBalance = newOutstanding,
                    PaymentStatus = ComputeStatus(charge.Fee, newPaid),
                };
                result = new(payment, updatedCharge);
            },
            ct,
            IsolationLevel.RepeatableRead
        );

        return result!;
    }
}
