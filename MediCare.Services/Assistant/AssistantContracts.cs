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
    string ClinicFacts,
    string? DemoGuidance = null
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
        if (lower.TrimEnd('?', '.', '!') is "how do i reset my password" or "forgot password"
            or "i forgot my password" or "reset password" or "how can i reset my password")
            return Guide(Recovery);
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

        var help = WorkspaceHelp(lower, roles);
        if (help != null)
            return Guide(help);

        bool changing = ContainsAny(lower, "cancel", "reschedul", "move my", "change my", "cutoff", "policy");
        bool billing = ContainsAny(lower, "pay", "fee", "bill", "price", "cost", "balance", "refund");
        if (!changing && !billing && roles.Contains("Patient", StringComparer.OrdinalIgnoreCase) && IsOwnAppointmentQuery(lower))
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

        var doctors = await directory.ListAsync(new DoctorFilter(), ct);
        var policy = await schedules.Policy(ct);
        var specialties = doctors
            .Select(d => d.SpecializationName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var faqAnswer = BuildFaqFallback(lower, policy, specialties, doctors, changing, billing, out var demoGuidance);
        if (faqAnswer == null)
            return Guide("I can help you use MediCare. Try asking about a doctor, a booking, payments, records, email codes or your workspace. Which task are you working on?");

        var facts = BuildClinicFacts(policy, specialties, doctors);
        var roleLabel = roles.FirstOrDefault() ?? "User";

        try
        {
            var external = await provider.CompleteAsync(
                new AiPromptContext(roleLabel, "Explain this public clinic guidance: " + faqAnswer, facts, demoGuidance),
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
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            // Fall through deterministically to the local FAQ fallback when external AI fails.
        }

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
        IReadOnlyList<DoctorListResponse> doctors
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
        return string.Join(" ", parts);
    }

    private static string? BuildFaqFallback(
        string lower,
        ClinicPolicy policy,
        IReadOnlyList<string> specialties,
        IReadOnlyList<DoctorListResponse> doctors,
        bool changing,
        bool billing,
        out string? demoGuidance
    )
    {
        var answers = new List<string>();
        if (changing)
            answers.Add($"Open Appointments and select Cancel or Reschedule on a confirmed visit. Choose a new slot if moving the visit. Make changes at least {policy.CancellationHours} hours before the start time ({policy.TimeZoneId}).");

        if (billing)
            answers.Add($"Check the fee in {policy.Currency} on the doctor's profile. Pay at the clinic desk after your consultation by cash, card or bank transfer. Open Billing to review your balance. Ask the desk about refunds.");

        // Only public navigation templates qualify for the demo. Directory results stay local.
        var navigationCount = answers.Count;
        if (ContainsAny(lower, "specialt", "specialit", "service", "department"))
            answers.Add(specialties.Count == 0
                ? "No specialties with approved doctors are published yet."
                : $"Available specialties include {string.Join(", ", specialties)}.");

        var specialty = specialties.FirstOrDefault(name => name.Length > 0 && lower.Contains(name, StringComparison.OrdinalIgnoreCase));
        if (specialty != null || (answers.Count == 0 && ContainsAny(lower, "doctor", "physician", "provider")))
        {
            var matches = doctors.Where(d => specialty == null || d.SpecializationName.Equals(specialty, StringComparison.OrdinalIgnoreCase));
            answers.Add(doctors.Count == 0
                ? "No approved doctors are currently listed."
                : $"Find a doctor shows profiles and available times. Listings include {string.Join("; ", matches.Take(10).Select(d => $"{d.DisplayName} - {d.SpecializationName} ({d.City})"))}.");
        }

        bool includesDirectory = answers.Count != navigationCount;
        if (!changing && (ContainsAny(lower, "book", "slot", "schedule a", "make a visit")
            || (answers.Count == 0 && lower.Contains("appointment"))))
            answers.Add($"Open Find a doctor, choose a doctor and visit type, then select an available time at least {policy.NoticeHours} hours ahead and up to {policy.HorizonDays} days out ({policy.TimeZoneId}). Review the fee and terms, then confirm consent.");

        var answer = answers.Count == 0 ? null : string.Join("\n\n", answers);
        demoGuidance = includesDirectory ? null : answer;
        return answer;
    }

    private const string Recovery =
        "On the sign-in screen choose Recover access, enter your registered email and select Request code. Check your spam folder or use Resend code. Choose Verify code, then Reset password. Never share your code in chat.";

    private static AssistantReply Guide(string answer) =>
        new(answer, "LocalGuide", true, false, StandardDisclaimer);

    private static bool ContainsAny(string text, params string[] terms) => terms.Any(text.Contains);

    private static string? WorkspaceHelp(string text, IReadOnlyCollection<string> roles)
    {
        bool Has(params string[] terms) => ContainsAny(text, terms);
        bool Role(string role) => roles.Contains(role, StringComparer.OrdinalIgnoreCase);

        if (Has("otp", "verification code", "reset code", "recover access", "email code", "forgot my login"))
            return Recovery;
        if (Has("notification", "reminder", "inbox", "alerts"))
            return "Open Inbox to review reminders and updates. Choose Mark read on a notification.";
        if (Has("sign up", "register as", "create account", "create an account"))
            return "Choose Create account on the sign-in screen. Patients can register directly. Doctor applications need manager approval.";
        if (Role("Doctor"))
        {
            if (Has("leave", "vacation", "time off", "schedule"))
                return "Open My schedule to review your calendar and request leave. A manager reviews the request.";
            if (Has("consultation", "note", "attachment", "document", "finish a visit"))
                return "Open Consultations to start a checked-in visit. Save drafts in Notes & prescriptions. Complete the visit in Consultations before releasing a record.";
        }
        if (Role("Manager"))
        {
            if (Has("report", "export", "csv"))
                return "Open Reports & exports, select the report and date range, then export the results.";
            if (Has("leave", "vacation", "schedule", "break"))
                return "Open Schedule & leave to manage working hours and breaks. Review affected visits before deciding a leave request.";
            if (Has("approval", "approve", "application", "staff", "receptionist"))
                return "Open Settings & staff to review doctor applications or create a receptionist account.";
            if (Has("add a specialty", "add a doctor", "edit a doctor"))
                return "Open Doctors & specialties to manage specialties and edit approved doctor listings.";
        }
        if (Role("Receptionist"))
        {
            if (Has("check-in", "check in", "arrived", "no-show"))
                return "Open Check-in desk, find today's appointment and confirm the patient's details before recording attendance.";
            if (Has("collect", "payment", "balance"))
                return "Open Collections, select a completed visit and verify the outstanding balance before recording the payment method and amount.";
            if (Has("book", "register"))
                return "Open Register & book. Find or register the patient, then select a doctor, visit type and available time.";
            if (Has("contact", "replacement"))
                return "Open Contact work to log contact attempts and arrange a replacement visit.";
        }
        if (Role("Patient") && Has("records", "my record", "download", "print", "attachment"))
            return "Open My records and select a released visit to print it or download attachments. Drafts are visible only to clinic staff.";
        if (Role("Patient") && Has("my profile", "my phone", "my email"))
            return "Open Account & profile to review your contact details.";
        return null;
    }
}
