using DepiProject.Data;
using DepiProject.DTOs;
using DepiProject.Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DepiProject.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SpecializationsController : ControllerBase
    {
        private readonly DepiDbContext _context;

        public SpecializationsController(DepiDbContext context)
        {
            _context = context;
        }

        // GET: api/Specializations
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetActiveSpecializations()
        {
            var specializations = await _context.Specializations
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .ToListAsync();

            return Ok(specializations);
        }

        // POST: api/Specializations
        [HttpPost]
        [Authorize(Roles = "Manager")]
        public async Task<IActionResult> CreateSpecialization(
            CreateSpecializationRequest request)
        {
            var name = request.Name.Trim();

            var exists = await _context.Specializations
                .AnyAsync(s => s.Name == name);

            if (exists)
            {
                return Conflict("This specialization already exists.");
            }

            var specialization = new Specialization
            {
                Name = name,
                Description = request.Description?.Trim(),
                IsActive = true
            };

            _context.Specializations.Add(specialization);
            await _context.SaveChangesAsync();

            return StatusCode(201, specialization);
        }

        // GET: api/Specializations/1
        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetSpecializationById(int id)
        {
            var specialization = await _context.Specializations
                .FirstOrDefaultAsync(s => s.SpecializationId == id);

            if (specialization == null)
            {
                return NotFound("Specialization not found.");
            }

            return Ok(specialization);
        }

        // PUT: api/Specializations/1
        [HttpPut("{id}")]
        [Authorize(Roles = "Manager")]
        public async Task<IActionResult> UpdateSpecialization(
            int id,
            CreateSpecializationRequest request)
        {
            var specialization = await _context.Specializations
                .FindAsync(id);

            if (specialization == null)
            {
                return NotFound("Specialization not found.");
            }

            var name = request.Name.Trim();

            var exists = await _context.Specializations
                .AnyAsync(s =>
                    s.Name == name &&
                    s.SpecializationId != id);

            if (exists)
            {
                return Conflict("This specialization already exists.");
            }

            specialization.Name = name;
            specialization.Description = request.Description?.Trim();

            await _context.SaveChangesAsync();

            return Ok(specialization);
        }

        // PUT: api/Specializations/1/deactivate
        [HttpPut("{id}/deactivate")]
        [Authorize(Roles = "Manager")]
        public async Task<IActionResult> DeactivateSpecialization(int id)
        {
            var specialization = await _context.Specializations
                .FindAsync(id);

            if (specialization == null)
            {
                return NotFound("Specialization not found.");
            }

            if (!specialization.IsActive)
            {
                return BadRequest("Specialization is already inactive.");
            }

            specialization.IsActive = false;

            await _context.SaveChangesAsync();

            return Ok("Specialization deactivated successfully.");
        }
    }
}
