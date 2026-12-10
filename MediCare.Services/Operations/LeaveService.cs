using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using MediCare.Services.Booking;
using MediCare.Services.Persistence;
using MediCare.Services.Scheduling;

namespace MediCare.Services.Operations;

public sealed record SubmitLeave(DateTime LocalStart, DateTime LocalEnd, string Reason);

public sealed record LeaveDecision(
    int ExpectedVersion,
    string Reason,
    string? ImpactRevision = null,
    bool Acknowledge = false
);

public sealed record LeaveView(
    Guid Id,
    int DoctorId,
    string Doctor,
    DateTimeOffset StartUtc,
    DateTimeOffset EndUtc,
    string TimeZoneId,
    string Reason,
    string State,
    int Version,
    DateTimeOffset CreatedUtc
);

public sealed record LeaveTransition(
    int Version,
    string Actor,
    string State,
    string Reason,
    DateTimeOffset At
);

public sealed record ImpactRow(
    int AppointmentId,
    Guid? Reference,
    string Patient,
    string Status,
    int? Version,
    DateTimeOffset? StartUtc,
    DateTimeOffset? EndUtc,
    DateTime LocalStart,
    DateTime LocalEnd,
    bool Manual
);

public sealed record LeaveImpact(string Revision, IReadOnlyList<ImpactRow> Appointments, int Count);

public interface ILeaveStore
{
    Task<List<LeaveView>> List(int? doctor, CancellationToken ct);
    Task<LeaveView?> Find(Guid id, CancellationToken ct);
    Task<List<LeaveTransition>> History(Guid id, CancellationToken ct);
    Task<bool> Manager(string actor, CancellationToken ct);
    void Create(LeaveView item, string actor);
    Task<List<ImpactRow>> Impact(LeaveView leave, DateTimeOffset now, CancellationToken ct);
    Task CancelAndQueue(
        LeaveView leave,
        List<ImpactRow> rows,
        string actor,
        DateTimeOffset now,
        CancellationToken ct
    );
    Task Transition(
        LeaveView leave,
        string state,
        string actor,
        string reason,
        DateTimeOffset now,
        CancellationToken ct
    );
}

public sealed class LeaveService(
    ILeaveStore store,
    IScheduleRepository schedule,
    IUnitOfWork work,
    TimeProvider clock
)
{
    public async Task<int> Doctor(string actor, CancellationToken ct) =>
        await schedule.OwnDoctor(actor, ct)
        ?? throw new BookingError(403, "An active doctor account is required.");

    public async Task<LeaveView> Submit(string actor, SubmitLeave input, CancellationToken ct)
    {
        var doctor = await Doctor(actor, ct);
        var policy = await schedule.Policy(ct);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(policy.TimeZoneId);
        DateTimeOffset Instant(DateTime local)
        {
            if (
                local.Kind != DateTimeKind.Unspecified
                || zone.IsInvalidTime(local)
                || zone.IsAmbiguousTime(local)
            )
                throw new BookingError(
                    400,
                    "Choose an unambiguous clinic-local time without an offset."
                );
            return TimeZoneInfo.ConvertTimeToUtc(local, zone);
        }
        var start = Instant(input.LocalStart);
        var end = Instant(input.LocalEnd);
        var now = clock.GetUtcNow();
        if (
            end <= start
            || end <= now
            || string.IsNullOrWhiteSpace(input.Reason)
            || input.Reason.Length > 500
        )
            throw new BookingError(
                400,
                "Supply a valid leave interval and a private reason of up to 500 characters."
            );
        var item = new LeaveView(
            Guid.NewGuid(),
            doctor,
            "",
            start,
            end,
            zone.Id,
            input.Reason.Trim(),
            "Pending",
            1,
            now
        );
        store.Create(item, actor);
        await work.SaveChangesAsync(ct);
        return (await store.Find(item.Id, ct))!;
    }

    private async Task<LeaveView> Find(Guid id, CancellationToken ct) =>
        await store.Find(id, ct) ?? throw new BookingError(404, "Leave request not found.");

    private async Task<LeaveImpact> Snapshot(LeaveView leave, CancellationToken ct)
    {
        var rows = await store.Impact(leave, clock.GetUtcNow(), ct);
        var revision = Convert.ToHexString(
            SHA256.HashData(
                JsonSerializer.SerializeToUtf8Bytes(
                    new
                    {
                        leave.Id,
                        leave.Version,
                        rows,
                    }
                )
            )
        );
        return new(revision, rows, rows.Count);
    }

    public async Task<LeaveImpact> Preview(Guid id, CancellationToken ct) =>
        await Snapshot(await Find(id, ct), ct);

    public async Task<LeaveView> Decide(
        Guid id,
        string state,
        string actor,
        bool manager,
        LeaveDecision decision,
        CancellationToken ct
    )
    {
        var lookup = await Find(id, ct);
        if (!manager && lookup.DoctorId != await Doctor(actor, ct))
            throw new BookingError(404, "Leave request not found.");
        if (string.IsNullOrWhiteSpace(decision.Reason) || decision.Reason.Length > 500)
            throw new BookingError(400, "A decision reason is required (maximum 500 characters).");
        await work.ExecuteInTransactionAsync(
            async token =>
            {
                await schedule.LockDoctor(lookup.DoctorId, token);
                var leave = await Find(id, token);
                if (manager && !await store.Manager(actor, token))
                    throw new BookingError(403, "Manager access is required.");
                if (leave.Version != decision.ExpectedVersion)
                    throw new BookingError(409, "Leave request changed. Refresh and review again.");
                bool allowed = state switch
                {
                    "Approved" or "Rejected" => manager
                        && leave.State == "Pending"
                        && await schedule.OwnDoctor(actor, token) != leave.DoctorId,
                    "Withdrawn" => manager
                        ? leave.State == "Approved"
                        : leave.State == "Pending" && await Doctor(actor, token) == leave.DoctorId,
                    _ => false,
                };
                if (!allowed)
                    throw new BookingError(409, "This transition is unavailable.");
                if (state == "Approved")
                {
                    if (leave.EndUtc <= clock.GetUtcNow())
                        throw new BookingError(409, "The requested interval has ended.");
                    var snapshot = await Snapshot(leave, token);
                    if (!decision.Acknowledge || snapshot.Revision != decision.ImpactRevision)
                        throw new BookingError(409, "Refresh and acknowledge the current impact.");
                    if (snapshot.Appointments.Any(x => x.Manual))
                        throw new BookingError(
                            409,
                            "Manual coordination is required before approval."
                        );
                    await store.CancelAndQueue(
                        leave,
                        snapshot.Appointments.ToList(),
                        actor,
                        clock.GetUtcNow(),
                        token
                    );
                }
                await store.Transition(
                    leave,
                    state,
                    actor,
                    decision.Reason.Trim(),
                    clock.GetUtcNow(),
                    token
                );
                await work.SaveChangesAsync(token);
            },
            ct,
            IsolationLevel.RepeatableRead
        );
        return await Find(id, ct);
    }
}
