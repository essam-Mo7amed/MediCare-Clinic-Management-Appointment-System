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
    public class DoctorsController : ControllerBase
    {
        private readonly DepiDbContext _context;

        public DoctorsController(DepiDbContext context)
        {
            _context = context;
        }

        // GET: api/Doctors
        [HttpGet]
        public async Task<IActionResult> GetApprovedDoctors()
        {
            var doctors = await _context.Doctors
                .Where(d =>
                    d.ApprovalStatus == DoctorApprovalStatus.Approved &&
                    d.IsActive &&
                    d.User.IsActive &&
                    d.Specialization.IsActive)
                .Select(d => new DoctorListResponse
                {
                    DoctorId = d.DoctorId,
                    DisplayName = d.DisplayName,
                    Email = d.User.Email!,
                    PhoneNumber = d.User.PhoneNumber,
                    SpecializationName = d.Specialization.Name,
                    City = d.City,
                    ProfileImageKey = d.ProfileImageKey
                })
                .ToListAsync();

            return Ok(doctors);
        }
        // GET: api/Doctors/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetDoctorById(int id)
        {
            var doctor = await _context.Doctors
                .Where(d =>
                    d.DoctorId == id &&
                    d.ApprovalStatus == DoctorApprovalStatus.Approved &&
                    d.IsActive &&
                    d.User.IsActive &&
                    d.Specialization.IsActive)
                .Select(d => new DoctorListResponse
                {
                    DoctorId = d.DoctorId,
                    DisplayName = d.DisplayName,
                    Email = d.User.Email!,
                    PhoneNumber = d.User.PhoneNumber,
                    SpecializationName = d.Specialization.Name,
                    City = d.City,
                    ProfileImageKey = d.ProfileImageKey
                })
                .FirstOrDefaultAsync();

            if (doctor == null)
            {
                return NotFound("Doctor not found.");
            }

            return Ok(doctor);
        }
        // GET: api/Doctors/search?name=Ahmed
        [HttpGet("search")]
        public async Task<IActionResult> SearchDoctors([FromQuery] string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return BadRequest("Please enter a doctor name to search.");
            }

            var doctors = await _context.Doctors
                .Where(d =>
                    d.ApprovalStatus == DoctorApprovalStatus.Approved &&
                    d.IsActive &&
                    d.User.IsActive &&
                    d.Specialization.IsActive &&
                    d.DisplayName.Contains(name.Trim()))
                .Select(d => new DoctorListResponse
                {
                    DoctorId = d.DoctorId,
                    DisplayName = d.DisplayName,
                    Email = d.User.Email!,
                    PhoneNumber = d.User.PhoneNumber,
                    SpecializationName = d.Specialization.Name,
                    City = d.City,
                    ProfileImageKey = d.ProfileImageKey
                })
                .ToListAsync();

            return Ok(doctors);
        }
        // GET: api/Doctors/by-specialization/{specializationId}
        [HttpGet("by-specialization/{specializationId}")]
        public async Task<IActionResult> GetDoctorsBySpecialization(int specializationId)
        {
            var doctors = await _context.Doctors
                .Where(d =>
                    d.SpecializationId == specializationId &&
                    d.ApprovalStatus == DoctorApprovalStatus.Approved &&
                    d.IsActive &&
                    d.User.IsActive &&
                    d.Specialization.IsActive)
                .Select(d => new DoctorListResponse
                {
                    DoctorId = d.DoctorId,
                    DisplayName = d.DisplayName,
                    Email = d.User.Email!,
                    PhoneNumber = d.User.PhoneNumber,
                    SpecializationName = d.Specialization.Name,
                    City = d.City,
                    ProfileImageKey = d.ProfileImageKey
                })
                .ToListAsync();

            return Ok(doctors);
        }
        // GET: api/Doctors/by-city?city=Tanta
        [HttpGet("by-city")]
        public async Task<IActionResult> GetDoctorsByCity([FromQuery] string city)
        {
            if (string.IsNullOrWhiteSpace(city))
            {
                return BadRequest("Please enter a city.");
            }

            var doctors = await _context.Doctors
                .Where(d =>
                    d.City.Contains(city.Trim()) &&
                    d.ApprovalStatus == DoctorApprovalStatus.Approved &&
                    d.IsActive &&
                    d.User.IsActive &&
                    d.Specialization.IsActive)
                .Select(d => new DoctorListResponse
                {
                    DoctorId = d.DoctorId,
                    DisplayName = d.DisplayName,
                    Email = d.User.Email!,
                    PhoneNumber = d.User.PhoneNumber,
                    SpecializationName = d.Specialization.Name,
                    City = d.City,
                    ProfileImageKey = d.ProfileImageKey
                })
                .ToListAsync();

            return Ok(doctors);
        }
        // GET: api/Doctors/available?date=2026-12-05&startTime=09:00&endTime=10:00
        [HttpGet("available")]
        public async Task<IActionResult> GetAvailableDoctors(
            [FromQuery] DateTime date,
            [FromQuery] TimeSpan startTime,
            [FromQuery] TimeSpan endTime)
        {
            if (date == default || startTime >= endTime)
            {
                return BadRequest("Please provide a valid date and time range.");
            }

            var requestedStart = date.Date.Add(startTime);
            var requestedEnd = date.Date.Add(endTime);

            if (requestedStart <= DateTime.Now)
            {
                return BadRequest("Please provide a future time range.");
            }

            var doctors = await _context.Doctors
                .Where(d =>
                    d.ApprovalStatus == DoctorApprovalStatus.Approved &&
                    d.IsActive &&
                    d.User.IsActive &&
                    d.Specialization.IsActive &&

                    _context.WorkingHours.Any(w =>
                        w.DoctorId == d.DoctorId &&
                        w.DayOfWeek == date.DayOfWeek &&
                        w.StartTime <= startTime &&
                        w.EndTime >= endTime) &&

                    !_context.DoctorVacations.Any(v =>
                        v.DoctorId == d.DoctorId &&
                        v.StartDate <= date.Date &&
                        v.EndDate >= date.Date) &&

                    !_context.Appointments.Any(a =>
                        a.DoctorId == d.DoctorId &&
                        a.Status != AppointmentStatus.Cancelled &&
                        a.StartDateTime < requestedEnd &&
                        a.EndDateTime > requestedStart))
                .Select(d => new DoctorListResponse
                {
                    DoctorId = d.DoctorId,
                    DisplayName = d.DisplayName,
                    Email = d.User.Email!,
                    PhoneNumber = d.User.PhoneNumber,
                    SpecializationName = d.Specialization.Name,
                    City = d.City,
                    ProfileImageKey = d.ProfileImageKey
                })
                .ToListAsync();

            return Ok(doctors);
        }
        // PUT: api/Doctors/9
        [HttpPut("{id}")]
        [Authorize(Roles = "Manager")]
        public async Task<IActionResult> UpdateDoctor(
            int id,
            UpdateDoctorRequest request)
        {
            var doctor = await _context.Doctors
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.DoctorId == id);

            if (doctor == null)
            {
                return NotFound("Doctor not found.");
            }

            var specializationExists = await _context.Specializations
                .AnyAsync(s =>
                    s.SpecializationId == request.SpecializationId &&
                    s.IsActive);

            if (!specializationExists)
            {
                return BadRequest("Specialization not found or inactive.");
            }

            doctor.DisplayName = request.DisplayName.Trim();
            doctor.City = request.City.Trim();
            doctor.SpecializationId = request.SpecializationId;
            doctor.ProfileImageKey = request.ProfileImageKey?.Trim();

            doctor.User.FullName = request.DisplayName.Trim();

            await _context.SaveChangesAsync();

            return Ok("Doctor updated successfully.");
        }
        // PUT: api/Doctors/9/deactivate
        [HttpPut("{id}/deactivate")]
        [Authorize(Roles = "Manager")]
        public async Task<IActionResult> DeactivateDoctor(int id)
        {
            var doctor = await _context.Doctors
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.DoctorId == id);

            if (doctor == null)
            {
                return NotFound("Doctor not found.");
            }

            doctor.IsActive = false;
            doctor.User.IsActive = false;

            await _context.SaveChangesAsync();

            return Ok("Doctor deactivated successfully.");
        }
    }
}