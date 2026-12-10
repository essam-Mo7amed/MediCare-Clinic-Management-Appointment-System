using System.Data;
using System.Text.Json.Serialization;
using MediCare.Services.Booking;
using MediCare.Services.Persistence;
using MediCare.Services.Scheduling;

namespace MediCare.Services.Operations;

public sealed record ContactItem(
    int Id,
    Guid LeaveId,
    Guid OriginalReference,
    string Patient,
    string? Phone,
    string? Email,
    int DoctorId,
    string Doctor,
    int TypeId,
    string Type,
    DateTimeOffset OriginalStart,
    string State,
    int Version,
    DateTimeOffset CreatedUtc,
    DateTimeOffset? ResolvedUtc,
    Guid? ReplacementReference
);

public sealed record AttemptView(
    int Version,
    string Actor,
    string Channel,
    string Outcome,
    string? Notes,
    DateTimeOffset At
);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ContactRequest(
    int ExpectedVersion,
    Guid OperationKey,
    string Channel,
    string Outcome,
    string? Notes,
    DateTimeOffset? StartUtc = null,
    string? TermsVersion = null,
    bool Agreement = false,
    int? ReplacementDoctorId = null
);

public sealed record ContactResult(int Version, string State, Guid? ReplacementReference);

public sealed record ContactOwner(
    int DoctorId,
    int TypeId,
    int PatientId,
    string Owner,
    bool ClinicCancelled,
    string State,
    int Version
);

public interface IContactStore
{
    Task<List<ContactItem>> List(bool closed, int page, CancellationToken ct);
    Task<ContactOwner?> Owner(int id, CancellationToken ct);
    Task<List<AttemptView>> Attempts(int id, CancellationToken ct);
    Task<bool> Receptionist(string actor, CancellationToken ct);
    Task<ContactResult?> Replay(
        int id,
        Guid key,
        string actor,
        string fingerprint,
        CancellationToken ct
    );
    Task<ContactResult> Record(
        int id,
        string actor,
        ContactRequest input,
        string fingerprint,
        Guid? replacement,
        DateTimeOffset at,
        CancellationToken ct
    );
    Task<List<Guid>> Related(string actor, Guid reference, CancellationToken ct);
}

public sealed class ContactService(
    IContactStore store,
    IBookingStore bookings,
    IScheduleRepository schedule,
    BookingService booking,
    IUnitOfWork work,
    TimeProvider clock
)
{
    public async Task<ContactResult> Act(
        int id,
        string actor,
        ContactRequest input,
        CancellationToken ct
    )
    {
        bool replace = input.Outcome == "Accepted";
        if (
            input.ExpectedVersion < 1
            || input.OperationKey == Guid.Empty
            || input.ReplacementDoctorId is <= 0
            || input.Channel is not ("Phone" or "In person" or "Email")
            || input.Outcome is not ("Attempted" or "Unreachable" or "Declined" or "Accepted")
            || input.Notes?.Length > 500
            || (
                replace
                    ? !input.Agreement
                        || input.StartUtc is null
                        || input.StartUtc.Value.Offset != TimeSpan.Zero
                        || string.IsNullOrWhiteSpace(input.TermsVersion)
                    : input.Agreement
                        || input.StartUtc != null
                        || input.TermsVersion != null
                        || input.ReplacementDoctorId != null
            )
        )
            throw new BookingError(400, "Review the contact outcome and agreement details.");
        input = input with
        {
            Notes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim(),
        };
        var fingerprint = AppointmentFactory.Hash(input);
        var lookup =
            await store.Owner(id, ct) ?? throw new BookingError(404, "Contact task not found.");
        ContactResult? result = null;
        await work.ExecuteInTransactionAsync(
            async token =>
            {
                var targetDoctor = input.ReplacementDoctorId ?? lookup.DoctorId;
                if (lookup.TypeId == 2 && targetDoctor != lookup.DoctorId)
                    throw new BookingError(
                        409,
                        "Follow-up recommendations cannot transfer between doctors."
                    );
                foreach (var doctorId in new[] { lookup.DoctorId, targetDoctor }.Distinct().Order())
                    await schedule.LockDoctor(doctorId, token);
                await bookings.LockPatient(lookup.Owner, token);
                if (!await store.Receptionist(actor, token))
                    throw new BookingError(403, "An active receptionist account is required.");
                if (
                    await store.Replay(id, input.OperationKey, actor, fingerprint, token) is
                    { } replay
                )
                {
                    result = replay;
                    return;
                }
                var task =
                    await store.Owner(id, token)
                    ?? throw new BookingError(404, "Contact task not found.");
                if (
                    task.Version != input.ExpectedVersion
                    || task.State is "Resolved" or "Declined"
                    || !task.ClinicCancelled
                )
                    throw new BookingError(409, "Contact task changed. Review it again.");
                Guid? reference = null;
                if (replace)
                {
                    if (await bookings.ActivePatient(task.Owner, token) != task.PatientId)
                        throw new BookingError(409, "Patient account requires operational review.");
                    var request = new BookingRequest(
                        targetDoctor,
                        task.TypeId,
                        input.StartUtc!.Value,
                        input.TermsVersion!,
                        Guid.NewGuid(),
                        true,
                        null
                    );
                    var receipt = await booking.CreateLocked(
                        task.Owner,
                        task.PatientId,
                        request,
                        fingerprint,
                        "ReplacementBooked",
                        token
                    );
                    await work.SaveChangesAsync(token);
                    reference = receipt.Reference;
                }
                result = await store.Record(
                    id,
                    actor,
                    input,
                    fingerprint,
                    reference,
                    clock.GetUtcNow(),
                    token
                );
                await work.SaveChangesAsync(token);
            },
            ct,
            IsolationLevel.RepeatableRead
        );
        return result!;
    }
}
