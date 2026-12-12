using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using MediCare.Services.Persistence;
using MediCare.Services.Scheduling;

namespace MediCare.Services.Booking;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BookingRequest(
    int DoctorId,
    int TypeId,
    DateTimeOffset StartUtc,
    string TermsVersion,
    Guid IdempotencyKey,
    bool Consent,
    string? Notes
);

public sealed record Receipt(
    Guid Reference,
    int DoctorId,
    int PatientId,
    string Type,
    DateTimeOffset StartUtc,
    DateTimeOffset EndUtc,
    int DurationMinutes,
    decimal Fee,
    string Currency,
    ClinicPolicy Policy,
    string Status,
    int Version
);

public sealed record SavedBooking(string Fingerprint, Receipt Receipt);

public sealed record BookingDraft(
    Receipt Receipt,
    Slot Slot,
    Term Term,
    string UserId,
    Guid Key,
    string Fingerprint,
    string TermsVersion,
    string? Notes,
    DateTimeOffset CreatedUtc,
    int? RecommendationRecordId = null
);

public sealed class BookingError(int status, string message) : Exception(message)
{
    public int Status => status;
}

public interface IBookingStore
{
    Task<string?> PatientKey(int id, CancellationToken ct);
    Task LockPatient(string userId, CancellationToken ct);
    Task<int?> ActivePatient(string userId, CancellationToken ct);
    Task<SavedBooking?> Previous(string userId, Guid key, CancellationToken ct);
    Task<Receipt?> ByReference(string userId, Guid reference, CancellationToken ct);
    Task<bool> Overlaps(
        int patientId,
        Slot slot,
        CancellationToken ct,
        int? excludeAppointmentId = null
    );
    void Add(BookingDraft booking, string eventKind = "AppointmentBooked");
}

public interface IFollowUpEligibility
{
    Task<bool> CoversReservation(int appointmentId, DateTimeOffset start, CancellationToken ct);
    Task<int?> AvailableRecommendation(
        int patientId,
        int doctorId,
        DateTimeOffset start,
        CancellationToken ct
    );
}

public static class AppointmentFactory
{
    internal static string Hash(object value) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value)));

    public static string Version(Term term, ClinicPolicy policy) =>
        Hash(
            new
            {
                term.TypeId,
                term.Name,
                term.DurationMinutes,
                fee = term.Fee.ToString("G29", System.Globalization.CultureInfo.InvariantCulture),
                term.Currency,
                policy,
            }
        );

    public static BookingDraft Create(
        int patientId,
        string actor,
        BookingRequest request,
        Term term,
        ClinicPolicy policy,
        Slot slot,
        bool recommended,
        string fingerprint,
        DateTimeOffset now
    )
    {
        if (
            !term.Active
            || term.TypeId != request.TypeId
            || term.TypeId is not (1 or 2)
            || (term.TypeId == 2 && !recommended)
        )
            throw new BookingError(
                409,
                "This appointment type requires an eligible clinical recommendation."
            );
        if (
            !request.Consent
            || request.TermsVersion != Version(term, policy)
            || request.StartUtc != slot.StartUtc
            || slot.EndUtc - slot.StartUtc != TimeSpan.FromMinutes(term.DurationMinutes)
        )
            throw new BookingError(409, "Review the current appointment terms and availability.");
        var receipt = new Receipt(
            Guid.NewGuid(),
            request.DoctorId,
            patientId,
            term.Name,
            slot.StartUtc,
            slot.EndUtc,
            term.DurationMinutes,
            term.Fee,
            term.Currency,
            policy,
            "Confirmed",
            1
        );
        return new(
            receipt,
            slot,
            term,
            actor,
            request.IdempotencyKey,
            fingerprint,
            request.TermsVersion,
            request.Notes,
            now
        );
    }
}

public sealed class BookingService(
    IUnitOfWork work,
    IBookingStore bookings,
    IScheduleRepository schedules,
    SchedulingService availability,
    IFollowUpEligibility eligibility,
    TimeProvider clock
)
{
    public async Task<Receipt> Book(
        string actor,
        BookingRequest input,
        CancellationToken ct,
        int? assistedPatient = null
    )
    {
        if (
            input.IdempotencyKey == Guid.Empty
            || !input.Consent
            || string.IsNullOrWhiteSpace(input.TermsVersion)
            || input.Notes?.Length > 2000
            || input.StartUtc.Offset != TimeSpan.Zero
            || input.StartUtc == default
            || input.DoctorId <= 0
            || input.TypeId <= 0
        )
            throw new BookingError(
                400,
                "Supply a UTC slot, agreed terms, consent and a booking key. Notes may contain up to 2000 characters."
            );
        var request = input with
        {
            Notes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim(),
        };
        var fingerprint = AppointmentFactory.Hash(
            new
            {
                request.DoctorId,
                request.TypeId,
                request.StartUtc,
                request.TermsVersion,
                request.Notes,
            }
        );
        if (assistedPatient.HasValue)
            fingerprint = AppointmentFactory.Hash(new { assistedPatient, fingerprint });
        Receipt? result = null;
        await work.ExecuteInTransactionAsync(
            async token =>
            {
                await schedules.LockDoctor(request.DoctorId, token);

                var patient =
                    assistedPatient
                    ?? await bookings.ActivePatient(actor, token)
                    ?? throw new BookingError(403, "An active patient profile is required.");

                var patientKey =
                    await bookings.PatientKey(patient, token)
                    ?? throw new BookingError(409, "Patient profile is unavailable.");

                if (assistedPatient.HasValue)
                    await bookings.LockPatient(
                        $"staff-booking/{actor}/{request.IdempotencyKey}",
                        token
                    );

                await bookings.LockPatient(patientKey, token);

                if (await bookings.Previous(actor, request.IdempotencyKey, token) is { } previous)
                {
                    if (previous.Fingerprint != fingerprint)
                        throw new BookingError(
                            409,
                            "This booking key was already used for different details."
                        );
                    result = previous.Receipt;
                    return;
                }

                result = await CreateLocked(
                    actor,
                    patient,
                    request,
                    fingerprint,
                    assistedPatient.HasValue ? "ReceptionBooked" : "AppointmentBooked",
                    token
                );
                await work.SaveChangesAsync(token);
            },
            ct,
            System.Data.IsolationLevel.RepeatableRead
        );
        return result!;
    }

    // Both capacity locks and the caller's Unit of Work transaction must already be held.
    internal async Task<Receipt> CreateLocked(
        string actor,
        int patient,
        BookingRequest request,
        string fingerprint,
        string eventKind,
        CancellationToken token
    )
    {
        var schedule = await schedules.Schedule(request.DoctorId, token);
        var term =
            schedule?.Offerings.SingleOrDefault(x => x.TypeId == request.TypeId && x.Active)
            ?? throw new BookingError(409, "The selected doctor or offering is unavailable.");
        var policy = await schedules.Policy(token);
        if (AppointmentFactory.Version(term, policy) != request.TermsVersion)
            throw new BookingError(
                409,
                "Appointment terms changed. Review them and consent again."
            );
        var date = TimeZoneInfo.ConvertTime(
            request.StartUtc,
            TimeZoneInfo.FindSystemTimeZoneById(policy.TimeZoneId)
        );
        var slots = await availability.Slots(
            request.DoctorId,
            DateOnly.FromDateTime(date.DateTime),
            term.TypeId,
            token
        );
        var slot =
            slots
                .GetValueOrDefault(request.DoctorId)
                ?.SingleOrDefault(x => x.StartUtc == request.StartUtc)
            ?? throw new BookingError(409, "The selected time is unavailable.");
        if (await bookings.Overlaps(patient, slot, token))
            throw new BookingError(409, "This time overlaps an existing patient appointment.");
        var recommendation = term.TypeId == 2
            ? await eligibility.AvailableRecommendation(patient, request.DoctorId, slot.StartUtc, token)
            : null;
        var draft = AppointmentFactory.Create(
            patient,
            actor,
            request,
            term,
            policy,
            slot,
            recommendation.HasValue,
            fingerprint,
            clock.GetUtcNow()
        );
        bookings.Add(draft with { RecommendationRecordId = recommendation }, eventKind);
        return draft.Receipt;
    }
}
