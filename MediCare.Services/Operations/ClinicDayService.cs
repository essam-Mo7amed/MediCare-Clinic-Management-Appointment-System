using MediCare.Services.Booking;
using MediCare.Services.Scheduling;

namespace MediCare.Services.Operations;

public sealed class ClinicDayService(
    IScheduleRepository schedules,
    IDeskVisitStore visits,
    TimeProvider clock
)
{
    public async Task<ClinicDay> GetDay(
        DateOnly? date,
        string? doctorActor,
        bool waiting,
        CancellationToken cancellationToken
    )
    {
        var now = clock.GetUtcNow();
        var zone = TimeZoneInfo.FindSystemTimeZoneById(
            (await schedules.Policy(cancellationToken)).TimeZoneId
        );
        var localDate = date ?? DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        if (localDate == DateOnly.MaxValue)
            throw new BookingError(400, "Invalid day.");

        var items = await visits.Day(
            localDate.ToDateTime(TimeOnly.MinValue),
            doctorActor,
            waiting,
            cancellationToken
        );

        return new(now, localDate, zone.Id, items);
    }
}
