using DepiProject.Data;
using DepiProject.DTOs;
using DepiProject.Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DepiProject.Controllers
{
    [Route("api/[controller]")]
    [ServiceFilter(typeof(ScheduleWriteFilter))]
    [ApiController]
    public class WorkingHoursController : ControllerBase
    {
        private readonly DepiDbContext _context;

        public WorkingHoursController(DepiDbContext context)
        {
            _context = context;
        }

        // GET: api/WorkingHours/doctor/5
        [HttpGet("doctor/{doctorId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetDoctorWorkingHours(int doctorId)
        {
            var doctorExists = await _context.Doctors
                .AnyAsync(d => d.DoctorId == doctorId && d.IsActive && d.User.IsActive && d.Specialization.IsActive &&
                        d.ApprovalStatus == DepiProject.Model.Enums.DoctorApprovalStatus.Approved);

            if (!doctorExists)
            {
                return NotFound("Doctor not found.");
            }

            var workingHours = await _context.WorkingHours
                .Where(w => w.DoctorId == doctorId)
                .OrderBy(w => w.DayOfWeek)
                .ThenBy(w => w.StartTime)
                .Select(w => new WorkingHourResponse
                {
                    WorkingHourId = w.WorkingHourId,
                    DoctorId = w.DoctorId,
                    DayOfWeek = w.DayOfWeek,
                    StartTime = w.StartTime,
                    EndTime = w.EndTime
                })
                .ToListAsync();

            return Ok(workingHours);
        }

        // POST: api/WorkingHours/doctor/5
        [HttpPost("doctor/{doctorId}")]
        [Authorize(Roles = "Manager")]
        public async Task<IActionResult> AddWorkingHour(
            int doctorId,
            CreateWorkingHourRequest request)
        {
            var doctor = await _context.Doctors
                .FirstOrDefaultAsync(d =>
                    d.DoctorId == doctorId &&
                    d.IsActive);

            if (doctor == null)
            {
                return NotFound("Doctor not found.");
            }

            if (request.EndTime <= request.StartTime)
            {
                return BadRequest(
                    "End time must be later than start time.");
            }

            var hasOverlap = await _context.WorkingHours
                .AnyAsync(w =>
                    w.DoctorId == doctorId &&
                    w.DayOfWeek == request.DayOfWeek &&
                    request.StartTime < w.EndTime &&
                    request.EndTime > w.StartTime);

            if (hasOverlap)
            {
                return Conflict(
                    "This working hour overlaps with an existing period.");
            }

            var workingHour = new WorkingHour
            {
                DoctorId = doctorId,
                DayOfWeek = request.DayOfWeek,
                StartTime = request.StartTime,
                EndTime = request.EndTime
            };

            _context.WorkingHours.Add(workingHour);
            await _context.SaveChangesAsync();

            var response = new WorkingHourResponse
            {
                WorkingHourId = workingHour.WorkingHourId,
                DoctorId = workingHour.DoctorId,
                DayOfWeek = workingHour.DayOfWeek,
                StartTime = workingHour.StartTime,
                EndTime = workingHour.EndTime
            };

            return StatusCode(201, response);
        }

        // PUT: api/WorkingHours/3
        [HttpPut("{workingHourId}")]
        [Authorize(Roles = "Manager")]
        public async Task<IActionResult> UpdateWorkingHour(
            int workingHourId,
            CreateWorkingHourRequest request)
        {
            var workingHour = await _context.WorkingHours
                .FirstOrDefaultAsync(w =>
                    w.WorkingHourId == workingHourId);

            if (workingHour == null)
            {
                return NotFound("Working hour not found.");
            }

            if (request.EndTime <= request.StartTime)
            {
                return BadRequest(
                    "End time must be later than start time.");
            }

            var hasOverlap = await _context.WorkingHours
                .AnyAsync(w =>
                    w.DoctorId == workingHour.DoctorId &&
                    w.DayOfWeek == request.DayOfWeek &&
                    w.WorkingHourId != workingHourId &&
                    request.StartTime < w.EndTime &&
                    request.EndTime > w.StartTime);

            if (hasOverlap)
            {
                return Conflict(
                    "This working hour overlaps with an existing period.");
            }

            workingHour.DayOfWeek = request.DayOfWeek;
            workingHour.StartTime = request.StartTime;
            workingHour.EndTime = request.EndTime;

            await _context.SaveChangesAsync();

            var response = new WorkingHourResponse
            {
                WorkingHourId = workingHour.WorkingHourId,
                DoctorId = workingHour.DoctorId,
                DayOfWeek = workingHour.DayOfWeek,
                StartTime = workingHour.StartTime,
                EndTime = workingHour.EndTime
            };

            return Ok(response);
        }

        // DELETE: api/WorkingHours/3
        [HttpDelete("{workingHourId}")]
        [Authorize(Roles = "Manager")]
        public async Task<IActionResult> DeleteWorkingHour(
            int workingHourId)
        {
            var workingHour = await _context.WorkingHours
                .FirstOrDefaultAsync(w =>
                    w.WorkingHourId == workingHourId);

            if (workingHour == null)
            {
                return NotFound("Working hour not found.");
            }

            _context.WorkingHours.Remove(workingHour);
            await _context.SaveChangesAsync();

            return Ok("Working hour deleted successfully.");
        }

    }
}
