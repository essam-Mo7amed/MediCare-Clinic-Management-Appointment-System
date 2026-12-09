using MediCare.Services.Persistence;
using MediCare.Services.Scheduling;

namespace MediCare.Services.Directory;

public sealed record DoctorFilter(string? Name = null, string? City = null, int? SpecializationId = null);
public sealed record DirectoryTimeRange(DateTime Date, TimeSpan Start, TimeSpan End, int TypeId = 1)
{
    public string? ValidationError(DateTime now)
    {
        if (Date == default || Start < TimeSpan.Zero || End >= TimeSpan.FromDays(1) || Start >= End || TypeId is not (1 or 2))
            return "Please provide a valid date and time range.";
        if (Date.Date.Add(Start) <= now)
            return "Please provide a future time range.";
        return null;
    }
}

public interface IDoctorRepository : IReadRepository<DoctorFilter, DoctorListResponse>
{
    Task<DoctorListResponse?> FindAsync(int id, CancellationToken cancellationToken);
}

public interface IDoctorDirectoryService
{
    Task<IReadOnlyList<DoctorListResponse>> ListAsync(DoctorFilter filter, CancellationToken cancellationToken);
    Task<DoctorListResponse?> FindAsync(int id, CancellationToken cancellationToken);
    Task<AvailabilitySearchResult> AvailableAsync(DirectoryTimeRange range, CancellationToken cancellationToken);
}

public sealed record AvailabilitySearchResult(IReadOnlyList<DoctorListResponse> Doctors, string? Error);

public sealed class DoctorDirectoryService(IDoctorRepository doctors, TimeProvider clock, IScheduleRepository store, SchedulingService scheduling) : IDoctorDirectoryService
{
    public Task<IReadOnlyList<DoctorListResponse>> ListAsync(DoctorFilter filter, CancellationToken cancellationToken) =>
        doctors.ListAsync(filter with { Name = filter.Name?.Trim(), City = filter.City?.Trim() }, cancellationToken);

    public Task<DoctorListResponse?> FindAsync(int id, CancellationToken cancellationToken) =>
        doctors.FindAsync(id, cancellationToken);

    public async Task<AvailabilitySearchResult> AvailableAsync(DirectoryTimeRange range, CancellationToken cancellationToken)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById((await store.Policy(cancellationToken)).TimeZoneId);
        var error = range.ValidationError(TimeZoneInfo.ConvertTime(clock.GetUtcNow(),zone).DateTime);
        if (error != null)
            return new([], error);
        var slots = await scheduling.Slots(null,DateOnly.FromDateTime(range.Date),range.TypeId,cancellationToken);
        var matches = slots.Where(x => x.Value.Any(s => s.StartDateTime.TimeOfDay == range.Start && s.EndDateTime.TimeOfDay == range.End))
            .Select(x => x.Key).ToHashSet();
        var visible = await doctors.ListAsync(new DoctorFilter(),cancellationToken);
        return new(visible.Where(d => matches.Contains(d.DoctorId)).ToList(),null);
    }
}
