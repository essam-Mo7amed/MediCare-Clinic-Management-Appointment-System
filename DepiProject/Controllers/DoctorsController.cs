using DepiProject.Data;
using DepiProject.DTOs;
using MediCare.Services.Directory;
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

        private readonly IDoctorDirectoryService _directory;

        public DoctorsController(DepiDbContext context, IDoctorDirectoryService directory)
        {
            _context = context;
            _directory = directory;
        }

        [HttpGet]
        public async Task<IActionResult> GetApprovedDoctors(CancellationToken cancellationToken) =>
            Ok(await _directory.ListAsync(new DoctorFilter(), cancellationToken));

        [HttpGet("{id}")]
        public async Task<IActionResult> GetDoctorById(int id, CancellationToken cancellationToken)
        {
            var doctor = await _directory.FindAsync(id, cancellationToken);
            return doctor == null ? NotFound("Doctor not found.") : Ok(doctor);
        }

        [HttpGet("search")]
        public async Task<IActionResult> SearchDoctors(
            [FromQuery] string name,
            CancellationToken cancellationToken
        )
        {
            if (string.IsNullOrWhiteSpace(name))
                return BadRequest("Please enter a doctor name to search.");

            return Ok(await _directory.ListAsync(new DoctorFilter(Name: name), cancellationToken));
        }

        [HttpGet("by-specialization/{specializationId}")]
        public async Task<IActionResult> GetDoctorsBySpecialization(
            int specializationId,
            CancellationToken cancellationToken
        ) =>
            Ok(
                await _directory.ListAsync(
                    new DoctorFilter(SpecializationId: specializationId),
                    cancellationToken
                )
            );

        [HttpGet("by-city")]
        public async Task<IActionResult> GetDoctorsByCity(
            [FromQuery] string city,
            CancellationToken cancellationToken
        )
        {
            if (string.IsNullOrWhiteSpace(city))
                return BadRequest("Please enter a city.");
            return Ok(await _directory.ListAsync(new DoctorFilter(City: city), cancellationToken));
        }

        [HttpGet("available")]
        public async Task<IActionResult> GetAvailableDoctors(
            [FromQuery] DateTime date,
            [FromQuery] TimeSpan startTime,
            [FromQuery] TimeSpan endTime,
            CancellationToken cancellationToken,
            [FromQuery] int typeId = 1
        )
        {
            var result = await _directory.AvailableAsync(
                new DirectoryTimeRange(date, startTime, endTime, typeId),
                cancellationToken
            );

            return result.Error == null ? Ok(result.Doctors) : BadRequest(result.Error);
        }

        // PUT: api/Doctors/9
        [HttpPut("{id}")]
        [Authorize(Roles = "Manager")]
        public async Task<IActionResult> UpdateDoctor(int id, UpdateDoctorRequest request)
        {
            var doctor = await _context
                .Doctors.Include(d => d.User)
                .FirstOrDefaultAsync(d => d.DoctorId == id);

            if (doctor == null)
            {
                return NotFound("Doctor not found.");
            }

            var specializationExists = await _context.Specializations.AnyAsync(s =>
                s.SpecializationId == request.SpecializationId && s.IsActive
            );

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
            var doctor = await _context
                .Doctors.Include(d => d.User)
                .FirstOrDefaultAsync(d => d.DoctorId == id);

            if (doctor == null)
            {
                return NotFound("Doctor not found.");
            }

            doctor.IsActive = false;
            doctor.User.IsActive = false;
            doctor.User.SecurityStamp = Guid.NewGuid().ToString("N");

            await _context.SaveChangesAsync();

            return Ok("Doctor deactivated successfully.");
        }
    }
}
