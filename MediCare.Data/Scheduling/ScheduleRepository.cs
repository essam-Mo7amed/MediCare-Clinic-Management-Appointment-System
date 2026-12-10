using DepiProject.Data;
using MediCare.Services.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Scheduling;

public sealed class ScheduleRepository(DepiDbContext db) : IScheduleRepository
{
    public Task<int?> HourOwner(int id, CancellationToken ct) =>
        db
            .WorkingHours.Where(x => x.WorkingHourId == id)
            .Select(x => (int?)x.DoctorId)
            .SingleOrDefaultAsync(ct);

    public Task<int?> VacationOwner(int id, CancellationToken ct) =>
        db
            .DoctorVacations.Where(x => x.DoctorVacationId == id)
            .Select(x => (int?)x.DoctorId)
            .SingleOrDefaultAsync(ct);

    public async Task<bool> LockDoctor(int doctorId, CancellationToken ct)
    {
        await MediCare.Data.Booking.CapacityLock.Acquire(db,"booking/doctor/"+doctorId,ct);
        return await db.Doctors.AnyAsync(d => d.DoctorId == doctorId,ct);
    }

    public Task<bool> HasProtectedCapacity(
        int doctorId,
        DateTimeOffset now,
        CancellationToken ct
    ) =>
        db.CapacityBlocking()
            .AnyAsync(x => x.DoctorId == doctorId && (x.EndUtc == null || x.EndUtc > now), ct);

    public Task<ClinicPolicy> Policy(CancellationToken ct) =>
        db.Set<ClinicPolicy>().AsNoTracking().SingleAsync(ct);

    public Task<int?> OwnDoctor(string userId, CancellationToken ct) =>
        db
            .Doctors.Where(d => d.UserId == userId)
            .Select(d => (int?)d.DoctorId)
            .SingleOrDefaultAsync(ct);

    public async Task<DoctorSchedule?> Schedule(int doctorId, CancellationToken ct)
    {
        if (!await db.PublicDoctors().AnyAsync(d => d.DoctorId == doctorId, ct))
            return null;
        var terms = await db.Set<DoctorOffering>()
            .Where(x => x.DoctorId == doctorId)
            .OrderBy(x => x.TypeId)
            .Select(x => new Term(
                x.TypeId,
                x.Type.Name,
                x.DurationMinutes,
                x.Fee,
                x.Currency,
                x.Active
            ))
            .ToListAsync(ct);
        var hours = await db
            .WorkingHours.Where(x => x.DoctorId == doctorId)
            .OrderBy(x => x.StartTime)
            .Select(x => new WeeklyInterval(x.WorkingHourId, x.DayOfWeek, x.StartTime, x.EndTime))
            .ToListAsync(ct);
        var breaks = await db.Set<DoctorBreak>()
            .Where(x => x.DoctorId == doctorId)
            .OrderBy(x => x.StartTime)
            .Select(x => new WeeklyInterval(x.Id, x.DayOfWeek, x.StartTime, x.EndTime))
            .ToListAsync(ct);
        return new(doctorId, terms, hours, breaks);
    }

    public async Task<List<DaySchedule>> Day(
        int? doctorId,
        int typeId,
        DateOnly date,
        CancellationToken ct, int? excludeAppointmentId = null
    )
    {
        var offered = await db.Set<DoctorOffering>()
            .Where(x =>
                x.Active
                && x.TypeId == typeId
                && (doctorId == null || x.DoctorId == doctorId)
                && db.PublicDoctors().Select(d => d.DoctorId).Contains(x.DoctorId)
            )
            .Select(x => new { x.DoctorId, x.DurationMinutes })
            .ToListAsync(ct);
        if (offered.Count == 0)
            return [];
        var ids = offered.Select(x => x.DoctorId).ToArray();
        var day = date.ToDateTime(TimeOnly.MinValue);
        var hours = await db
            .WorkingHours.AsNoTracking()
            .Where(x => ids.Contains(x.DoctorId) && x.DayOfWeek == date.DayOfWeek)
            .ToListAsync(ct);
        var breaks = await db.Set<DoctorBreak>()
            .AsNoTracking()
            .Where(x => ids.Contains(x.DoctorId) && x.DayOfWeek == date.DayOfWeek)
            .ToListAsync(ct);
        var leave = (
            await db
                .DoctorVacations.Where(x =>
                    ids.Contains(x.DoctorId) && x.StartDate <= day && x.EndDate >= day
                )
                .Select(x => x.DoctorId)
                .ToListAsync(ct)
        ).ToHashSet();
        // Any clinic offset lies inside this coarse UTC envelope. SlotRules tests exact overlap.
        var nominalUtc = new DateTimeOffset(day, TimeSpan.Zero);
        var lower = nominalUtc.AddDays(-1);
        var upper = nominalUtc.AddDays(2);
        var busy = await db.CapacityBlocking().Where(x => x.AppointmentId != excludeAppointmentId)
            .Where(x =>
                ids.Contains(x.DoctorId)
                && (x.StartUtc == null || (x.StartUtc < upper && x.EndUtc > lower))
            )
            .Select(x => new
            {
                x.DoctorId,
                x.StartUtc,
                x.EndUtc,
            })
            .ToListAsync(ct);
        var approvedLeave = await db.Set<MediCare.Data.Operations.DoctorLeave>()
            .Where(x => ids.Contains(x.DoctorId) && x.State == "Approved" && x.StartUtc < upper && x.EndUtc > lower)
            .Select(x => new {x.DoctorId, StartUtc=(DateTimeOffset?)x.StartUtc,EndUtc=(DateTimeOffset?)x.EndUtc}).ToListAsync(ct);
        busy.AddRange(approvedLeave);
        var working = hours.ToLookup(
            x => x.DoctorId,
            x => new WeeklyInterval(x.WorkingHourId, x.DayOfWeek, x.StartTime, x.EndTime)
        );
        var pauses = breaks.ToLookup(
            x => x.DoctorId,
            x => new WeeklyInterval(x.Id, x.DayOfWeek, x.StartTime, x.EndTime)
        );
        var reservations = busy.ToLookup(
            x => x.DoctorId,
            x => new BusyInterval(x.StartUtc, x.EndUtc)
        );
        return offered
            .Select(x => new DaySchedule(
                x.DoctorId,
                x.DurationMinutes,
                working[x.DoctorId].ToList(),
                pauses[x.DoctorId].ToList(),
                leave.Contains(x.DoctorId),
                reservations[x.DoctorId].ToList()
            ))
            .ToList();
    }

    public async Task SaveOffering(
        int doctorId,
        int typeId,
        OfferingInput input,
        CancellationToken ct
    )
    {
        var offers = db.Set<DoctorOffering>();
        var offer = await offers.FindAsync([doctorId, typeId], ct);
        if (offer == null)
        {
            offer = new DoctorOffering { DoctorId = doctorId, TypeId = typeId };
            offers.Add(offer);
        }
        offer.Currency = (await Policy(ct)).Currency;
        offer.DurationMinutes = input.DurationMinutes;
        offer.Fee = input.Fee;
        offer.Active = input.Active;
    }

    public void AddBreak(int doctorId, WeeklyInterval x) =>
        db.Add(
            new DoctorBreak
            {
                DoctorId = doctorId,
                DayOfWeek = x.DayOfWeek,
                StartTime = x.StartTime,
                EndTime = x.EndTime,
            }
        );

    public async Task<bool> RemoveBreak(int doctorId, int id, CancellationToken ct)
    {
        var item = await db.Set<DoctorBreak>()
            .SingleOrDefaultAsync(x => x.DoctorId == doctorId && x.Id == id, ct);
        if (item == null)
            return false;
        db.Remove(item);
        return true;
    }
}
