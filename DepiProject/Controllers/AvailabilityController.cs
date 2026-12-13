using DepiProject.Data;
using DepiProject.DTOs;
using DepiProject.Model.Enums;
using MediCare.Services.Scheduling;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DepiProject.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AvailabilityController : ControllerBase
    {
        private readonly DepiDbContext _context;

        public AvailabilityController(DepiDbContext context)
        {
            _context = context;
        }
        [HttpGet("doctor/{doctorId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetDoctorAvailability(
    int doctorId,
    [FromQuery] DoctorAvailabilityRequest request,
    [FromServices] SchedulingService scheduling,
    CancellationToken ct, int typeId = 1)
        {

            if (request.Date == default || typeId is not (1 or 2))
                return BadRequest("Choose a valid date and appointment type.");

            if (request.SlotDurationMinutes < 5 ||
                request.SlotDurationMinutes > 240)
            {
                return BadRequest(
                    "Slot duration must be between 5 and 240 minutes.");
            }

            var doctor = await _context.Doctors
                .FirstOrDefaultAsync(d =>
                    d.DoctorId == doctorId &&
                    d.IsActive && d.User.IsActive && d.Specialization.IsActive &&
                    d.ApprovalStatus == DoctorApprovalStatus.Approved, ct);

            if (doctor == null)
                return NotFound("Doctor not found or not approved.");

            // Booking and directory must present the same published intervals.
            var date = DateOnly.FromDateTime(request.Date);
            var day = await scheduling.Slots(doctorId, date, typeId, ct);
            var slots = day.GetValueOrDefault(doctorId) ?? [];
            return Ok(new { doctorId, date, typeId, isAvailable = slots.Count > 0, availableSlots = slots });
        }
    }
}
