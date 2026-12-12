using System.Text.Json.Serialization;
using MediCare.Services.Persistence;
using MediCare.Services.Scheduling;

namespace MediCare.Services.Booking;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ChangeRequest(
    int ExpectedVersion,
    Guid IdempotencyKey,
    string? Reason,
    DateTimeOffset? StartUtc = null,
    string? TermsVersion = null,
    bool Consent = false
);

public sealed record Reservation(int Id, int TypeId, Receipt Receipt);

public sealed record ReplacementOptions(
    Term Offering,
    ClinicPolicy Policy,
    string TermsVersion,
    IReadOnlyList<Slot> Slots
);

public sealed record ChangeEntry(
    string Operation,
    DateTimeOffset At,
    string? Reason,
    Receipt Before,
    Receipt After
);

public enum AppointmentScope
{
    Patient,
    Assigned,
    Operations,
}

public sealed record AppointmentFilter(
    string View = "all",
    int Page = 1,
    int? DoctorId = null,
    string? Status = null,
    DateTimeOffset? From = null,
    DateTimeOffset? Until = null,
    int? Id = null
);

public sealed record AppointmentItem(
    int Id,
    Guid? Reference,
    string Doctor,
    string Specialization,
    string Patient,
    string Status,
    DateTime LocalStart,
    DateTime LocalEnd,
    DateTimeOffset? StartUtc,
    DateTimeOffset? EndUtc,
    string? Type,
    decimal? Fee,
    string? Currency,
    int? DurationMinutes,
    int? Version,
    bool CanChange,
    int? CutoffHours
);

public sealed record AppointmentPage(
    IReadOnlyList<AppointmentItem> Items,
    bool HasMore,
    string TimeZoneId
);

public interface IAppointmentStore
{
    Task<Reservation?> Owned(string actor, Guid reference, CancellationToken ct);
    Task<SavedBooking?> Replay(string actor, Guid key, CancellationToken ct);
    Task Apply(
        Reservation original,
        Receipt result,
        Slot? slot,
        string? termsVersion,
        string actor,
        ChangeRequest request,
        string operation,
        string fingerprint,
        DateTimeOffset at,
        CancellationToken ct
    );
    Task<AppointmentPage> List(
        string actor,
        AppointmentScope scope,
        AppointmentFilter filter,
        CancellationToken ct
    );
    Task<IReadOnlyList<ChangeEntry>> History(string actor, Guid reference, CancellationToken ct);
}

public sealed class AppointmentManagement(
    IFollowUpEligibility eligibility,
    IAppointmentStore store,
    IBookingStore bookings,
    IScheduleRepository schedules,
    SchedulingService availability,
    IUnitOfWork work,
    TimeProvider clock
)
{
    public static bool CanChange(
        string status,
        DateTimeOffset start,
        int cutoffHours,
        DateTimeOffset now
    ) => status == "Confirmed" && start > now && start - now >= TimeSpan.FromHours(cutoffHours);

    private async Task<Reservation> Owned(string actor, Guid reference, CancellationToken ct) =>
        await store.Owned(actor, reference, ct)
        ?? throw new BookingError(404, "Appointment not found.");

    private void CheckWindow(Receipt receipt)
    {
        if (
            !CanChange(
                receipt.Status,
                receipt.StartUtc,
                receipt.Policy.CancellationHours,
                clock.GetUtcNow()
            )
        )
            throw new BookingError(
                409,
                "The appointment status or saved change deadline prevents this change."
            );
    }

    private async Task<(Term, ClinicPolicy)> Terms(Reservation b, CancellationToken ct)
    {
        var schedule = await schedules.Schedule(b.Receipt.DoctorId, ct);
        var term =
            schedule?.Offerings.SingleOrDefault(x => x.TypeId == b.TypeId && x.Active)
            ?? throw new BookingError(409, "The original offering is unavailable.");
        return (term, await schedules.Policy(ct));
    }

    public async Task<ReplacementOptions> Options(
        string actor,
        Guid reference,
        DateOnly date,
        CancellationToken ct
    )
    {
        var b = await Owned(actor, reference, ct);
        CheckWindow(b.Receipt);
        var (term, policy) = await Terms(b, ct);
        var days = await availability.Slots(b.Receipt.DoctorId, date, b.TypeId, ct, b.Id);
        var slots = days.GetValueOrDefault(b.Receipt.DoctorId) ?? [];
        return new(
            term,
            policy,
            AppointmentFactory.Version(term, policy),
            slots.Where(x => x.StartUtc != b.Receipt.StartUtc).ToList()
        );
    }

    public async Task<Receipt> Change(
        string actor,
        Guid reference,
        bool move,
        ChangeRequest request,
        CancellationToken ct
    )
    {
        if (
            request.ExpectedVersion < 1
            || request.IdempotencyKey == Guid.Empty
            || request.Reason?.Length > 500
            || (
                move
                    ? !request.Consent
                        || request.StartUtc is null
                        || request.StartUtc.Value.Offset != TimeSpan.Zero
                        || string.IsNullOrWhiteSpace(request.TermsVersion)
                    : request.StartUtc != null || request.TermsVersion != null || request.Consent
            )
        )
            throw new BookingError(
                400,
                "Supply a version, operation key and valid change details."
            );
        request = request with
        {
            Reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim(),
        };
        var operation = move ? "PatientRescheduled" : "PatientCancelled";
        var fingerprint = AppointmentFactory.Hash(
            new
            {
                reference,
                operation,
                request.ExpectedVersion,
                request.StartUtc,
                request.TermsVersion,
                request.Reason,
            }
        );
        var lookup = await Owned(actor, reference, ct);
        Receipt? result = null;
        await work.ExecuteInTransactionAsync(
            async token =>
            {
                await schedules.LockDoctor(lookup.Receipt.DoctorId, token);
                await bookings.LockPatient(actor, token);
                var b = await Owned(actor, reference, token);
                var before = b.Receipt;
                if (await bookings.ActivePatient(actor, token) != before.PatientId)
                    throw new BookingError(403, "An active patient is required.");
                if (await store.Replay(actor, request.IdempotencyKey, token) is { } replay)
                {
                    if (replay.Fingerprint != fingerprint)
                        throw new BookingError(
                            409,
                            "Operation key already used for different details."
                        );
                    result = replay.Receipt;
                    return;
                }
                if (before.Version != request.ExpectedVersion)
                    throw new BookingError(
                        409,
                        "Appointment version changed. Review the latest details."
                    );
                CheckWindow(before);
                Slot? slot = null;
                if (move)
                {
                    if (b.TypeId == 2 && !await eligibility.CoversReservation(b.Id, request.StartUtc!.Value, token))
                        throw new BookingError(409, "The recommendation does not cover the replacement time.");
                    var (term, policy) = await Terms(b, token);
                    if (request.TermsVersion != AppointmentFactory.Version(term, policy))
                        throw new BookingError(
                            409,
                            "Replacement terms changed. Review and consent again."
                        );
                    var date = TimeZoneInfo.ConvertTime(
                        request.StartUtc!.Value,
                        TimeZoneInfo.FindSystemTimeZoneById(policy.TimeZoneId)
                    );
                    var days = await availability.Slots(
                        before.DoctorId,
                        DateOnly.FromDateTime(date.DateTime),
                        b.TypeId,
                        token,
                        b.Id
                    );
                    slot =
                        days.GetValueOrDefault(before.DoctorId)
                            ?.SingleOrDefault(x =>
                                x.StartUtc == request.StartUtc && x.StartUtc != before.StartUtc
                            )
                        ?? throw new BookingError(409, "Replacement time is unavailable.");
                    if (await bookings.Overlaps(before.PatientId, slot, token, b.Id))
                        throw new BookingError(409, "Replacement overlaps a patient appointment.");
                    result = before with
                    {
                        StartUtc = slot.StartUtc,
                        EndUtc = slot.EndUtc,
                        Type = term.Name,
                        DurationMinutes = term.DurationMinutes,
                        Fee = term.Fee,
                        Currency = term.Currency,
                        Policy = policy,
                        Version = before.Version + 1,
                    };
                }
                else
                    result = before with { Status = "Cancelled", Version = before.Version + 1 };
                await store.Apply(
                    b,
                    result,
                    slot,
                    request.TermsVersion,
                    actor,
                    request,
                    operation,
                    fingerprint,
                    clock.GetUtcNow(),
                    token
                );
                await work.SaveChangesAsync(token);
            },
            ct,
            System.Data.IsolationLevel.RepeatableRead
        );
        return result!;
    }
}
