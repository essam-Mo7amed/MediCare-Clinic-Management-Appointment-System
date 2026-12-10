using MediCare.Services.Directory;

namespace MediCare.Services.Scheduling;

public sealed record ClinicPolicy(int Id, string TimeZoneId, string Currency, int GridMinutes,
    int NoticeHours, int HorizonDays, int CancellationHours);
public sealed record Term(int TypeId, string Name, int DurationMinutes, decimal Fee, string Currency, bool Active);
public sealed record WeeklyInterval(int Id, DayOfWeek DayOfWeek, TimeSpan StartTime, TimeSpan EndTime);
public sealed record BusyInterval(DateTimeOffset? StartUtc, DateTimeOffset? EndUtc);
public sealed record Slot(DateTime StartDateTime, DateTime EndDateTime, DateTimeOffset StartUtc, DateTimeOffset EndUtc);
public sealed record DoctorSchedule(int DoctorId, IReadOnlyList<Term> Offerings, IReadOnlyList<WeeklyInterval> Hours,
    IReadOnlyList<WeeklyInterval> Breaks);
public sealed record DaySchedule(int DoctorId, int DurationMinutes, IReadOnlyList<WeeklyInterval> Hours,
    IReadOnlyList<WeeklyInterval> Breaks, bool OnVacation, IReadOnlyList<BusyInterval> Busy);
public sealed record OfferingInput(int DurationMinutes, decimal Fee, bool Active);

public interface IScheduleRepository
{
    Task<int?> HourOwner(int id, CancellationToken ct);
    Task<int?> VacationOwner(int id, CancellationToken ct);
    Task<bool> LockDoctor(int doctorId, CancellationToken ct);
    Task<bool> HasProtectedCapacity(int doctorId, DateTimeOffset now, CancellationToken ct);
    Task<ClinicPolicy> Policy(CancellationToken ct);
    Task<DoctorSchedule?> Schedule(int doctorId, CancellationToken ct);
    Task<int?> OwnDoctor(string userId, CancellationToken ct);
    Task<List<DaySchedule>> Day(int? doctorId, int typeId, DateOnly date, CancellationToken ct, int? excludeAppointmentId = null);
    Task SaveOffering(int doctorId, int typeId, OfferingInput input, CancellationToken ct);
    void AddBreak(int doctorId, WeeklyInterval interval);
    Task<bool> RemoveBreak(int doctorId, int id, CancellationToken ct);
}

public static class SlotRules
{
    public static bool ValidInterval(DayOfWeek day, TimeSpan start, TimeSpan end, int grid) =>
        Enum.IsDefined(day) && start >= TimeSpan.Zero && start < end && end < TimeSpan.FromDays(1) &&
        start.Ticks % TimeSpan.FromMinutes(grid).Ticks == 0 && end.Ticks % TimeSpan.FromMinutes(grid).Ticks == 0;

    public static List<Slot> Calculate(DaySchedule schedule, DateOnly date, ClinicPolicy policy, DateTimeOffset now)
    {
        var result = new List<Slot>();
        if (schedule.DurationMinutes <= 0 || schedule.DurationMinutes % policy.GridMinutes != 0 || schedule.OnVacation || schedule.Busy.Any(b => b.StartUtc == null || b.EndUtc == null)) return result;
        var zone = TimeZoneInfo.FindSystemTimeZoneById(policy.TimeZoneId);
        var earliest = now.AddHours(policy.NoticeHours);
        var latest = now.AddDays(policy.HorizonDays);
        if (date < DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(earliest, zone).DateTime) ||
            date > DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(latest, zone).DateTime)) return result;

        var midnight = date.ToDateTime(TimeOnly.MinValue);
        var step = TimeSpan.FromMinutes(policy.GridMinutes);
        var duration = TimeSpan.FromMinutes(schedule.DurationMinutes);
        foreach (var hours in schedule.Hours.Where(h => h.DayOfWeek == date.DayOfWeek))
        {
            var rounded = (hours.StartTime.Ticks + step.Ticks - 1) / step.Ticks * step.Ticks;
            for (var t = TimeSpan.FromTicks(rounded); t + duration <= hours.EndTime; t += step)
            {
                if (schedule.Breaks.Any(b => b.DayOfWeek == date.DayOfWeek && t < b.EndTime && t + duration > b.StartTime)) continue;
                var start = midnight.Add(t);
                var end = start.Add(duration);
                if (zone.IsInvalidTime(start) || zone.IsInvalidTime(end) || zone.IsAmbiguousTime(start) || zone.IsAmbiguousTime(end)) continue;
                DateTimeOffset utc = TimeZoneInfo.ConvertTimeToUtc(start, zone);
                DateTimeOffset finish = TimeZoneInfo.ConvertTimeToUtc(end, zone);
                if (finish - utc != duration || utc < earliest || utc > latest || utc <= now) continue;
                if (schedule.Busy.Any(b => utc < b.EndUtc && finish > b.StartUtc)) continue;
                result.Add(new Slot(start, end, utc, finish));
            }
        }
        return result.Distinct().OrderBy(s => s.StartUtc).ToList();
    }
}

public sealed class SchedulingService(IScheduleRepository store, TimeProvider clock)
{
    public async Task<Dictionary<int,List<Slot>>> Slots(int? doctorId, DateOnly date, int typeId, CancellationToken ct, int? excludeAppointmentId = null)
    {
        var policy = await store.Policy(ct);
        var now = clock.GetUtcNow();
        var zone = TimeZoneInfo.FindSystemTimeZoneById(policy.TimeZoneId);
        var first = TimeZoneInfo.ConvertTime(now.AddHours(policy.NoticeHours),zone);
        var last = TimeZoneInfo.ConvertTime(now.AddDays(policy.HorizonDays),zone);
        if (date < DateOnly.FromDateTime(first.DateTime) || date > DateOnly.FromDateTime(last.DateTime)) return [];
        var day = await store.Day(doctorId, typeId, date, ct, excludeAppointmentId);
        return day.ToDictionary(d => d.DoctorId, d => SlotRules.Calculate(d, date, policy, now));
    }

    public async Task<string?> Configure(int doctorId, int typeId, OfferingInput input, CancellationToken ct)
    {
        var policy = await store.Policy(ct);
        if (typeId is not (1 or 2) || input.DurationMinutes is < 5 or > 240 || input.DurationMinutes % policy.GridMinutes != 0)
            return "Choose a supported type and a grid-aligned duration from 5 to 240 minutes.";
        if (input.Fee < 0 || input.Fee > 9999999999.99m || decimal.Round(input.Fee, 2) != input.Fee)
            return "Enter a nonnegative fee with at most two decimal places.";
        await store.SaveOffering(doctorId,typeId,input,ct);
        return null;
    }

    public async Task<string?> AddBreak(int doctorId, WeeklyInterval interval, CancellationToken ct)
    {
        var policy = await store.Policy(ct);
        if (!SlotRules.ValidInterval(interval.DayOfWeek, interval.StartTime, interval.EndTime, policy.GridMinutes))
            return "Choose a valid grid-aligned interval.";
        var schedule = await store.Schedule(doctorId,ct);
        if (schedule == null || !schedule.Hours.Any(h => h.DayOfWeek == interval.DayOfWeek && h.StartTime <= interval.StartTime && h.EndTime >= interval.EndTime))
            return "A break must fit inside one published interval.";
        if (schedule.Breaks.Any(b => b.DayOfWeek == interval.DayOfWeek && b.StartTime < interval.EndTime && b.EndTime > interval.StartTime))
            return "This break overlaps an existing break.";
        store.AddBreak(doctorId,interval);
        return null;
    }
}
