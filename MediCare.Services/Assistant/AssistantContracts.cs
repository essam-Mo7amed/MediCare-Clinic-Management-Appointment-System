using System.Text.Json.Serialization;
using MediCare.Services.Booking;
using MediCare.Services.Directory;
using MediCare.Services.Scheduling;

namespace MediCare.Services.Assistant;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record AssistantQuestionRequest(string Message);

public sealed record AssistantReply(
    string Answer,
    string Mode,
    bool IsFallback,
    bool Refused,
    string Disclaimer
);

public sealed record AiPromptContext(
    string UserRole,
    string Question,
    string ClinicFacts
);

public sealed record AiProviderResponse(bool Handled, string? Answer, string ProviderLabel);

public interface IAiAssistantProvider
{
    Task<AiProviderResponse> CompleteAsync(AiPromptContext context, CancellationToken ct);
}

public sealed class AssistantService(
    IDoctorDirectoryService directory,
    IScheduleRepository schedules,
    IAppointmentStore appointments,
    IAiAssistantProvider provider
)
{
    private const string StandardDisclaimer =
        "Informational clinic assistant only. I cannot diagnose conditions, prescribe medication, modify bookings, or access private clinical records.";

    private static readonly string[] MedicalOrMutationBlockedTerms =
    [
        "diagnose",
        "diagnosis",
        "prescribe",
        "prescription",
        "dosage",
        "dose",
        "medication for",
        "which medicine",
        "what drug",
        "take antibiotic",
        "symptom mean",
        "treat my",
        "medical advice",
        "other patient",
        "another patient",
        "all patients",
        "select *",
        "drop table",
        "connection string",
        "jwt",
        "password",
        "secret",
        "api key",
        "token",
        "book an appointment for me now",
        "cancel my appointment for me",
        "reschedule my appointment for me",
        "delete appointment",
    ];

    public async Task<AssistantReply> AskAsync(
        string actorId,
        IReadOnlyCollection<string> roles,
        AssistantQuestionRequest input,
        CancellationToken ct
    )
    {
        var question = input.Message?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(question) || question.Length > 500)
            throw new BookingError(400, "Enter a question between 1 and 500 characters.");

        var lower = question.ToLowerInvariant();
        if (IsUnsafeRequest(lower))
        {
            return new AssistantReply(
                "I cannot diagnose medical conditions, prescribe medications or dosages, access private or other patients' records, expose internal credentials/SQL, or book/cancel/reschedule appointments automatically. Please consult a qualified clinician for medical advice (or seek emergency care for urgent symptoms) and use the clinic workspace screens for appointment actions.",
                "SafetyGuard",
                IsFallback: true,
                Refused: true,
                StandardDisclaimer
            );
        }

        var doctors = await directory.ListAsync(new DoctorFilter(), ct);
        var policy = await schedules.Policy(ct);
        var specialties = doctors
            .Select(d => d.SpecializationName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (roles.Contains("Patient", StringComparer.OrdinalIgnoreCase) && IsOwnAppointmentQuery(lower))
        {
            var mine = await appointments.List(
                actorId,
                AppointmentScope.Patient,
                new AppointmentFilter(View: "upcoming", Page: 1),
                ct
            );
            var ownUpcomingSummary = mine.Items.Count == 0
                ? "You currently have no upcoming confirmed appointments."
                : $"You have {mine.Items.Count} upcoming appointment(s); your next scheduled visit is with {mine.Items[0].Doctor} on {mine.Items[0].LocalStart:yyyy-MM-dd HH:mm} ({mine.TimeZoneId}).";
            // Answer caller-specific appointment lookups locally without sending personal booking details to external AI providers.
            return new AssistantReply(
                ownUpcomingSummary,
                "LocalClinicData",
                IsFallback: false,
                Refused: false,
                StandardDisclaimer
            );
        }

        var facts = BuildClinicFacts(policy, specialties, doctors, null);
        var roleLabel = roles.FirstOrDefault() ?? "User";

        try
        {
            var external = await provider.CompleteAsync(
                new AiPromptContext(roleLabel, "Explain this public clinic guidance: " + BuildFaqFallback(lower, policy, specialties, doctors, null), facts),
                ct
            );
            if (external.Handled && !string.IsNullOrWhiteSpace(external.Answer))
            {
                return new AssistantReply(
                    external.Answer.Trim(),
                    external.ProviderLabel,
                    IsFallback: false,
                    Refused: false,
                    StandardDisclaimer
                );
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Fall through deterministically to the local FAQ fallback when external AI fails.
        }

        var faqAnswer = BuildFaqFallback(lower, policy, specialties, doctors, null);
        return new AssistantReply(
            faqAnswer,
            "FaqFallback",
            IsFallback: true,
            Refused: false,
            StandardDisclaimer
        );
    }

    private static bool IsUnsafeRequest(string lower)
    {
        if (MedicalOrMutationBlockedTerms.Any(lower.Contains))
            return true;
        if (
            (lower.Contains("book ") || lower.Contains("cancel ") || lower.Contains("reschedule "))
            && (lower.Contains("automatically") || lower.Contains("for me") || lower.Contains("do it"))
        )
            return true;
        if (
            (lower.Contains("patient") || lower.Contains("medical record") || lower.Contains("clinical note"))
            && (lower.Contains("show all") || lower.Contains("someone else") || lower.Contains("list all") || lower.Contains("other"))
        )
            return true;
        return false;
    }

    private static bool IsOwnAppointmentQuery(string lower) =>
        lower.Contains("my appointment")
        || lower.Contains("my booking")
        || lower.Contains("next visit")
        || lower.Contains("upcoming");

    private static string BuildClinicFacts(
        ClinicPolicy policy,
        IReadOnlyList<string> specialties,
        IReadOnlyList<DoctorListResponse> doctors,
        string? ownUpcomingSummary
    )
    {
        var docList = doctors.Count == 0
            ? "No approved doctors currently published."
            : string.Join("; ", doctors.Take(15).Select(d => $"{d.DisplayName} ({d.SpecializationName}, {d.City})"));
        var specList = specialties.Count == 0 ? "None published yet" : string.Join(", ", specialties);
        var parts = new List<string>
        {
            $"Clinic timezone: {policy.TimeZoneId}; Currency: {policy.Currency}.",
            $"Booking window: at least {policy.NoticeHours} hours notice, up to {policy.HorizonDays} days ahead, {policy.GridMinutes}-minute grid.",
            $"Patient cancellation/rescheduling cutoff: {policy.CancellationHours} hours before appointment start.",
            $"Available specialties: {specList}.",
            $"Approved doctors: {docList}.",
        };
        if (ownUpcomingSummary != null)
            parts.Add($"Caller's own appointment info: {ownUpcomingSummary}");
        return string.Join(" ", parts);
    }

    private static string BuildFaqFallback(
        string lower,
        ClinicPolicy policy,
        IReadOnlyList<string> specialties,
        IReadOnlyList<DoctorListResponse> doctors,
        string? ownUpcomingSummary
    )
    {
        if (ownUpcomingSummary != null)
            return ownUpcomingSummary;

        if (lower.Contains("cancel") || lower.Contains("reschedule") || lower.Contains("cutoff") || lower.Contains("policy"))
            return $"Patients can cancel or reschedule confirmed appointments at least {policy.CancellationHours} hours before the scheduled start time from My Appointments. All times follow {policy.TimeZoneId}.";

        if (lower.Contains("book") || lower.Contains("how") || lower.Contains("slot") || lower.Contains("appointment"))
            return $"To book an appointment, open Find a doctor, choose an approved doctor and appointment type, select an available {policy.GridMinutes}-minute slot (at least {policy.NoticeHours} hours ahead and up to {policy.HorizonDays} days in advance), review the {policy.Currency} fee and terms, and confirm consent.";

        if (lower.Contains("specialt") || lower.Contains("service") || lower.Contains("department"))
            return specialties.Count == 0
                ? "No active specialties with approved doctors are published yet."
                : $"Available clinic specialties currently include: {string.Join(", ", specialties)}.";

        if (lower.Contains("doctor") || lower.Contains("who"))
            return doctors.Count == 0
                ? "No approved doctors are currently listed in the directory."
                : $"Currently published doctors: {string.Join("; ", doctors.Take(10).Select(d => $"{d.DisplayName} — {d.SpecializationName} ({d.City})"))}.";

        if (lower.Contains("pay") || lower.Contains("fee") || lower.Contains("bill") || lower.Contains("price") || lower.Contains("cost"))
            return $"Consultation fees are displayed in {policy.Currency} on each doctor's profile before booking consent. Payments for completed consultations are recorded at the clinic desk (Cash, Card, or BankTransfer), and patients can view their balances under Billing.";

        return $"FAQ fallback active: I can help with clinic specialties ({(specialties.Count == 0 ? "none published" : string.Join(", ", specialties))}), approved doctors ({doctors.Count} published), booking steps ({policy.NoticeHours}h–{policy.HorizonDays}d window), and our {policy.CancellationHours}-hour cancellation/rescheduling policy in {policy.TimeZoneId}.";
    }
}
