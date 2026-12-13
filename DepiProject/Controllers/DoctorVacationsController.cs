using DepiProject.Data;
using DepiProject.DTOs;
using DepiProject.Model;
using MediCare.Data.Scheduling;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DepiProject.Controllers
{
    [Route("api/[controller]")]
    [ServiceFilter(typeof(ScheduleWriteFilter))]
    [ApiController]
    public class DoctorVacationsController : ControllerBase
    {
        private readonly DepiDbContext _context;

        private readonly MediCare.Services.Scheduling.IScheduleRepository _schedules;
        private readonly TimeProvider _clock;

        private async Task<DateTime> Today() =>
            TimeZoneInfo
                .ConvertTime(
                    _clock.GetUtcNow(),
                    TimeZoneInfo.FindSystemTimeZoneById(
                        (await _schedules.Policy(HttpContext.RequestAborted)).TimeZoneId
                    )
                )
                .Date;

        public DoctorVacationsController(
            DepiDbContext context,
            MediCare.Services.Scheduling.IScheduleRepository schedules,
            TimeProvider clock
        )
        {
            _context = context;
            _schedules = schedules;
            _clock = clock;
        }

        [HttpGet("doctor/{doctorId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetDoctorVacations(int doctorId)
        {
            var doctorExists = await _context.PublicDoctors().AnyAsync(d => d.DoctorId == doctorId);

            if (!doctorExists)
                return NotFound("Doctor not found.");

            var vacations = await _context
                .DoctorVacations.Where(v => v.DoctorId == doctorId)
                .OrderBy(v => v.StartDate)
                .Select(v => new
                {
                    DoctorVacationId = v.DoctorVacationId,
                    DoctorId = v.DoctorId,
                    StartDate = v.StartDate,
                    EndDate = v.EndDate,
                })
                .ToListAsync();

            return Ok(vacations);
        }

        [HttpPost("doctor/{doctorId}")]
        [Authorize(Roles = "Manager")]
        public async Task<IActionResult> AddDoctorVacation(
            int doctorId,
            [FromBody] CreateDoctorVacationRequest request
        )
        {
            var doctorExists = await _context.Doctors.AnyAsync(d =>
                d.DoctorId == doctorId && d.IsActive
            );

            if (!doctorExists)
                return NotFound("Doctor not found.");

            if (request.StartDate.Date > request.EndDate.Date)
                return BadRequest("Start date cannot be after end date.");

            if (request.StartDate.Date < await Today())
                return BadRequest("Vacation cannot start in the past.");

            var hasOverlap = await _context.DoctorVacations.AnyAsync(v =>
                v.DoctorId == doctorId
                && request.StartDate.Date <= v.EndDate.Date
                && request.EndDate.Date >= v.StartDate.Date
            );

            if (hasOverlap)
                return Conflict("This vacation overlaps with an existing vacation.");

            var vacation = new DoctorVacation
            {
                DoctorId = doctorId,
                StartDate = request.StartDate.Date,
                EndDate = request.EndDate.Date,
                Reason = request.Reason?.Trim(),
            };

            _context.DoctorVacations.Add(vacation);
            await _context.SaveChangesAsync();

            var response = new DoctorVacationResponse
            {
                DoctorVacationId = vacation.DoctorVacationId,
                DoctorId = vacation.DoctorId,
                StartDate = vacation.StartDate,
                EndDate = vacation.EndDate,
                Reason = vacation.Reason,
            };

            return CreatedAtAction(
                nameof(GetDoctorVacations),
                new { doctorId = doctorId },
                response
            );
        }

        [HttpPut("{vacationId}")]
        [Authorize(Roles = "Manager")]
        public async Task<IActionResult> UpdateDoctorVacation(
            int vacationId,
            [FromBody] CreateDoctorVacationRequest request
        )
        {
            var vacation = await _context.DoctorVacations.FirstOrDefaultAsync(v =>
                v.DoctorVacationId == vacationId
            );

            if (vacation == null)
                return NotFound("Vacation not found.");

            if (request.StartDate.Date > request.EndDate.Date)
                return BadRequest("Start date cannot be after end date.");

            if (request.StartDate.Date < await Today())
                return BadRequest("Vacation cannot start in the past.");

            var hasOverlap = await _context.DoctorVacations.AnyAsync(v =>
                v.DoctorId == vacation.DoctorId
                && v.DoctorVacationId != vacationId
                && request.StartDate.Date <= v.EndDate.Date
                && request.EndDate.Date >= v.StartDate.Date
            );

            if (hasOverlap)
                return Conflict("This vacation overlaps with another vacation.");

            vacation.StartDate = request.StartDate.Date;
            vacation.EndDate = request.EndDate.Date;
            vacation.Reason = request.Reason?.Trim();

            await _context.SaveChangesAsync();

            return Ok(
                new DoctorVacationResponse
                {
                    DoctorVacationId = vacation.DoctorVacationId,
                    DoctorId = vacation.DoctorId,
                    StartDate = vacation.StartDate,
                    EndDate = vacation.EndDate,
                    Reason = vacation.Reason,
                }
            );
        }

        [HttpDelete("{vacationId}")]
        [Authorize(Roles = "Manager")]
        public async Task<IActionResult> DeleteDoctorVacation(int vacationId)
        {
            var vacation = await _context.DoctorVacations.FirstOrDefaultAsync(v =>
                v.DoctorVacationId == vacationId
            );

            if (vacation == null)
                return NotFound("Vacation not found.");

            _context.DoctorVacations.Remove(vacation);
            await _context.SaveChangesAsync();

            return Ok("Vacation deleted successfully.");
        }
    }
}
