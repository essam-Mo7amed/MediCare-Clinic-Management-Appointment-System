using DepiProject.Data;
using DepiProject.DTOs;
using DepiProject.Model.Enums;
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
    [FromQuery] DoctorAvailabilityRequest request)
        {

            if (request.Date == default ||
                request.Date.Date < DateTime.Today)
            {
                return BadRequest("Please provide a valid future date.");
            }

            if (request.SlotDurationMinutes < 5 ||
                request.SlotDurationMinutes > 240)
            {
                return BadRequest(
                    "Slot duration must be between 5 and 240 minutes.");
            }

            var doctor = await _context.Doctors
                .FirstOrDefaultAsync(d =>
                    d.DoctorId == doctorId &&
                    d.IsActive &&
                    d.ApprovalStatus == DoctorApprovalStatus.Approved);

            if (doctor == null)
                return NotFound("Doctor not found or not approved.");

            var date = request.Date.Date;
            var nextDate = date.AddDays(1);

            // Get doctor's working hours for the requested day
            var workingHours = await _context.WorkingHours
                .Where(w =>
                    w.DoctorId == doctorId &&
                    w.DayOfWeek == date.DayOfWeek)
                .OrderBy(w => w.StartTime)
                .ToListAsync();

            // Check if the doctor has a vacation on this date
            var hasVacation = await _context.DoctorVacations
                .AnyAsync(v =>
                    v.DoctorId == doctorId &&
                    v.StartDate.Date <= date &&
                    v.EndDate.Date >= date);

            var response = new DoctorAvailabilityResponse
            {
                DoctorId = doctorId,
                Date = date
            };

            if (!workingHours.Any() || hasVacation)
                return Ok(response);

            // Get appointments that overlap with the requested date
            var appointments = await _context.Appointments
                .Where(a =>
                    a.DoctorId == doctorId &&
                    a.StartDateTime < nextDate &&
                    a.EndDateTime > date &&
                    (a.Status == AppointmentStatus.Pending ||
                     a.Status == AppointmentStatus.Confirmed))
                .ToListAsync();

            // Generate available time slots
            foreach (var workingHour in workingHours)
            {
                var slotStart = date.Add(workingHour.StartTime);
                var workingEnd = date.Add(workingHour.EndTime);

                while (slotStart.AddMinutes(request.SlotDurationMinutes)
                       <= workingEnd)
                {
                    var slotEnd = slotStart.AddMinutes(
                        request.SlotDurationMinutes);

                    var isBooked = appointments.Any(a =>
                        slotStart < a.EndDateTime &&
                        slotEnd > a.StartDateTime);

                    if (!isBooked)
                    {
                        response.AvailableSlots.Add(new AvailableTimeSlot
                        {
                            StartDateTime = slotStart,
                            EndDateTime = slotEnd
                        });
                    }

                    slotStart = slotEnd;
                }
            }

            response.IsAvailable = response.AvailableSlots.Any();

            return Ok(response);
        }
    }
}
