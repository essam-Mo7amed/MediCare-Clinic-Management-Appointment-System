
using DepiProject.Data;
using DepiProject.DTOs;
using DepiProject.Model;
using DepiProject.Model.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DepiProject.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Manager")]
    public class ManagerController : ControllerBase
    {
        private readonly UserManager<User> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly DepiDbContext _context;
        public ManagerController(
            UserManager<User> userManager,
            RoleManager<IdentityRole> roleManager, DepiDbContext context)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
        }

        [HttpPost("create-receptionist")]
        public async Task<IActionResult> CreateReceptionist(
            [FromBody] CreateReceptionistRequest request)
        {
            // 1. Check if email already exists
            var existingUser =
                await _userManager.FindByEmailAsync(request.Email);

            if (existingUser != null)
            {
                return BadRequest(new
                {
                    message = "This email is already registered."
                });
            }

            // 2. Check if Receptionist role exists
            bool roleExists =
                await _roleManager.RoleExistsAsync("Receptionist");

            if (!roleExists)
            {
                return StatusCode(500, new
                {
                    message = "Receptionist role is not configured."
                });
            }

            // 3. Create the user
            var receptionist = new User
            {
                FullName = request.FullName,
                UserName = request.Email,
                Email = request.Email,
                PhoneNumber = request.PhoneNumber,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await _userManager.CreateAsync(
                receptionist,
                request.Password
            );

            if (!createResult.Succeeded)
            {
                return BadRequest(new
                {
                    message = "Could not create receptionist account.",
                    errors = createResult.Errors.Select(e => e.Description)
                });
            }

            // 4. Assign Receptionist role
            var roleResult = await _userManager.AddToRoleAsync(
                receptionist,
                "Receptionist"
            );

            if (!roleResult.Succeeded)
            {
                // Remove the user if role assignment fails
                await _userManager.DeleteAsync(receptionist);

                return StatusCode(500, new
                {
                    message = "Account was created but role assignment failed.",
                    errors = roleResult.Errors.Select(e => e.Description)
                });
            }

            // 5. Return success response
            return Ok(new
            {
                message = "Receptionist account created successfully.",
                userId = receptionist.Id,
                fullName = receptionist.FullName,
                email = receptionist.Email,
                role = "Receptionist"
            });
        }

        ////////////////////////////////////////////////////////////////////////////////////////////////
        [HttpGet("doctor-applications/pending")]
        public async Task<IActionResult> GetPendingDoctorApplications()
        {
            var applications = await _context.Doctors
                .Where(d => d.ApprovalStatus == DoctorApprovalStatus.Pending)
                .Include(d => d.User)
                .Include(d => d.Specialization)
                .OrderBy(d => d.CreatedAt)
                .Select(d => new
                {
                    d.DoctorId,
                    d.DisplayName,
                    Email = d.User.Email,
                    PhoneNumber = d.User.PhoneNumber,
                    Specialization = d.Specialization.Name,
                    d.CreatedAt,
                    ApprovalStatus = d.ApprovalStatus.ToString()
                })
                .ToListAsync();

            return Ok(applications);
        }


        [HttpPut("doctor-applications/{doctorId}/decision")]
        public async Task<IActionResult> DecideDoctorApplication(
    int doctorId,
    [FromBody] DoctorApplicationDecisionRequest request)
        {
            // 1. Find doctor application
            var doctor = await _context.Doctors
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.DoctorId == doctorId);

            if (doctor == null)
            {
                return NotFound(new
                {
                    message = "Doctor application not found."
                });
            }

            // 2. Only pending applications can be reviewed
            if (doctor.ApprovalStatus != DoctorApprovalStatus.Pending)
            {
                return BadRequest(new
                {
                    message = "This application has already been reviewed."
                });
            }

            // 3. Get current Manager ID from JWT
            var managerId = _userManager.GetUserId(User);

            if (managerId == null)
            {
                return Unauthorized();
            }

            // 4. If rejected, require a reason
            if (!request.IsApproved &&
                string.IsNullOrWhiteSpace(request.RejectionReason))
            {
                return BadRequest(new
                {
                    message = "Rejection reason is required."
                });
            }

            // 5. Make sure Doctor role exists
            if (request.IsApproved &&
                !await _roleManager.RoleExistsAsync("Doctor"))
            {
                return StatusCode(500, new
                {
                    message = "Doctor role is not configured."
                });
            }

            // 6. Begin transaction
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                if (request.IsApproved)
                {
                    // Assign Doctor role
                    var roleResult = await _userManager.AddToRoleAsync(
                        doctor.User,
                        "Doctor"
                    );

                    if (!roleResult.Succeeded)
                    {
                        await transaction.RollbackAsync();

                        return BadRequest(new
                        {
                            message = "Could not assign Doctor role.",
                            errors = roleResult.Errors.Select(e => e.Description)
                        });
                    }

                    doctor.ApprovalStatus = DoctorApprovalStatus.Approved;
                    doctor.RejectionReason = null;
                }
                else
                {
                    // Reject application without granting Doctor role
                    doctor.ApprovalStatus = DoctorApprovalStatus.Rejected;
                    doctor.RejectionReason = request.RejectionReason!.Trim();
                }

                // Save review information
                doctor.ReviewedAt = DateTime.UtcNow;
                doctor.ReviewedByUserId = managerId;

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                return Ok(new
                {
                    message = request.IsApproved
                        ? "Doctor application approved successfully."
                        : "Doctor application rejected successfully.",

                    doctorId = doctor.DoctorId,
                    doctorName = doctor.DisplayName,
                    approvalStatus = doctor.ApprovalStatus.ToString(),
                    reviewedAt = doctor.ReviewedAt,
                    reviewedBy = managerId,
                    rejectionReason = doctor.RejectionReason
                });
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

    }
}
