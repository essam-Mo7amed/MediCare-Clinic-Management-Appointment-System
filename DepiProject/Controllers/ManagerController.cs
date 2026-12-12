using DepiProject.Data;
using DepiProject.DTOs;
using DepiProject.Model;
using DepiProject.Model.Enums;
using MediCare.Services.Administration;
using MediCare.Services.Booking;
using MediCare.Services.Notifications;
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
        private readonly AdminReportService _reports;
        private readonly INotificationRealtimePublisher? _realtime;

        public ManagerController(
            UserManager<User> userManager,
            RoleManager<IdentityRole> roleManager,
            DepiDbContext context,
            AdminReportService reports,
            INotificationRealtimePublisher? realtime = null
        )
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
            _reports = reports;
            _realtime = realtime;
        }

        [HttpPost("create-receptionist")]
        public async Task<IActionResult> CreateReceptionist(
            [FromBody] CreateReceptionistRequest request
        )
        {
            // 1. Check if email already exists
            var existingUser = await _userManager.FindByEmailAsync(request.Email);

            if (existingUser != null)
            {
                return BadRequest(new { message = "This email is already registered." });
            }

            // 2. Check if Receptionist role exists
            bool roleExists = await _roleManager.RoleExistsAsync("Receptionist");

            if (!roleExists)
            {
                return StatusCode(500, new { message = "Receptionist role is not configured." });
            }

            // 3. Create the user
            var receptionist = new User
            {
                FullName = request.FullName,
                UserName = request.Email,
                Email = request.Email,
                PhoneNumber = request.PhoneNumber,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
            };

            var createResult = await _userManager.CreateAsync(receptionist, request.Password);

            if (!createResult.Succeeded)
            {
                return BadRequest(
                    new
                    {
                        message = "Could not create receptionist account.",
                        errors = createResult.Errors.Select(e => e.Description),
                    }
                );
            }

            // 4. Assign Receptionist role
            var roleResult = await _userManager.AddToRoleAsync(receptionist, "Receptionist");

            if (!roleResult.Succeeded)
            {
                // Remove the user if role assignment fails
                await _userManager.DeleteAsync(receptionist);

                return StatusCode(
                    500,
                    new
                    {
                        message = "Account was created but role assignment failed.",
                        errors = roleResult.Errors.Select(e => e.Description),
                    }
                );
            }

            // 5. Return success response
            return Ok(
                new
                {
                    message = "Receptionist account created successfully.",
                    userId = receptionist.Id,
                    fullName = receptionist.FullName,
                    email = receptionist.Email,
                    role = "Receptionist",
                }
            );
        }

        ////////////////////////////////////////////////////////////////////////////////////////////////
        [HttpGet("doctor-applications/pending")]
        public async Task<IActionResult> GetPendingDoctorApplications()
        {
            var applications = await _context
                .Doctors.Where(d => d.ApprovalStatus == DoctorApprovalStatus.Pending)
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
                    ApprovalStatus = d.ApprovalStatus.ToString(),
                })
                .ToListAsync();

            return Ok(applications);
        }

        [HttpPut("doctor-applications/{doctorId}/decision")]
        public async Task<IActionResult> DecideDoctorApplication(
            int doctorId,
            [FromBody] DoctorApplicationDecisionRequest request
        )
        {
            // 1. Find doctor application
            var doctor = await _context
                .Doctors.Include(d => d.User)
                .FirstOrDefaultAsync(d => d.DoctorId == doctorId);

            if (doctor == null)
            {
                return NotFound(new { message = "Doctor application not found." });
            }

            // 2. Only pending applications can be reviewed
            if (doctor.ApprovalStatus != DoctorApprovalStatus.Pending)
            {
                return BadRequest(new { message = "This application has already been reviewed." });
            }

            // 3. Get current Manager ID from JWT
            var managerId = _userManager.GetUserId(User);

            if (managerId == null)
            {
                return Unauthorized();
            }

            // 4. If rejected, require a reason
            if (!request.IsApproved && string.IsNullOrWhiteSpace(request.RejectionReason))
            {
                return BadRequest(new { message = "Rejection reason is required." });
            }

            // 5. Make sure Doctor role exists
            if (request.IsApproved && !await _roleManager.RoleExistsAsync("Doctor"))
            {
                return StatusCode(500, new { message = "Doctor role is not configured." });
            }

            // 6. Begin transaction
            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                if (request.IsApproved)
                {
                    // Assign Doctor role
                    var roleResult = await _userManager.AddToRoleAsync(doctor.User, "Doctor");

                    if (!roleResult.Succeeded)
                    {
                        await transaction.RollbackAsync();

                        return BadRequest(
                            new
                            {
                                message = "Could not assign Doctor role.",
                                errors = roleResult.Errors.Select(e => e.Description),
                            }
                        );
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

                return Ok(
                    new
                    {
                        message = request.IsApproved
                            ? "Doctor application approved successfully."
                            : "Doctor application rejected successfully.",

                        doctorId = doctor.DoctorId,
                        doctorName = doctor.DisplayName,
                        approvalStatus = doctor.ApprovalStatus.ToString(),
                        reviewedAt = doctor.ReviewedAt,
                        reviewedBy = managerId,
                        rejectionReason = doctor.RejectionReason,
                    }
                );
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        [HttpGet("users")]
        public async Task<IActionResult> ListUsers(
            [FromQuery] string? role,
            [FromQuery] bool? active,
            [FromQuery] string? q,
            CancellationToken ct
        )
        {
            var term = string.IsNullOrWhiteSpace(q) ? null : q.Trim().ToLower();
            var roleFilter = string.IsNullOrWhiteSpace(role) ? null : role.Trim();

            var query = _context.Users.AsNoTracking();
            if (active is bool isActive)
                query = query.Where(u => u.IsActive == isActive);
            if (term != null)
                query = query.Where(u =>
                    u.FullName.ToLower().Contains(term)
                    || (u.Email != null && u.Email.ToLower().Contains(term))
                );
            if (roleFilter != null)
                query = query.Where(u =>
                    _context.UserRoles.Any(ur =>
                        ur.UserId == u.Id
                        && _context.Roles.Any(r => r.Id == ur.RoleId && r.Name == roleFilter)
                    )
                );

            var rows = await query
                .OrderByDescending(u => u.CreatedAt)
                .Take(200)
                .Select(u => new
                {
                    u.Id,
                    u.FullName,
                    Email = u.Email ?? string.Empty,
                    u.PhoneNumber,
                    u.IsActive,
                    u.CreatedAt,
                    Roles = _context.UserRoles
                        .Where(ur => ur.UserId == u.Id)
                        .Join(_context.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name!)
                        .OrderBy(name => name)
                        .ToList(),
                    Doctor = _context.Doctors
                        .Where(d => d.UserId == u.Id)
                        .Select(d => new { d.DoctorId, Status = d.ApprovalStatus.ToString() })
                        .FirstOrDefault(),
                    PatientId = _context.Patients
                        .Where(p => p.UserId == u.Id)
                        .Select(p => (int?)p.PatientId)
                        .FirstOrDefault(),
                })
                .ToListAsync(ct);

            var items = rows
                .Select(x => new AdminUserItem(
                    x.Id,
                    x.FullName,
                    x.Email,
                    x.PhoneNumber,
                    x.Roles,
                    x.IsActive,
                    x.CreatedAt,
                    x.Doctor?.DoctorId,
                    x.Doctor?.Status,
                    x.PatientId
                ))
                .ToList();

            return Ok(items);
        }

        [HttpPut("users/{userId}/status")]
        public async Task<IActionResult> UpdateUserStatus(
            string userId,
            [FromBody] UpdateUserStatusRequest request,
            CancellationToken ct
        )
        {
            var managerId = _userManager.GetUserId(User);
            if (!request.IsActive && userId == managerId)
                return Conflict(
                    new { message = "You cannot deactivate your own active manager account." }
                );

            await using var transaction = await _context.Database.BeginTransactionAsync(ct);
            try
            {
                var user = await _context.Users.SingleOrDefaultAsync(u => u.Id == userId, ct);
                if (user == null)
                    return NotFound(new { message = "User account not found." });

                if (!request.IsActive)
                {
                    var isManager = await _context.UserRoles.AnyAsync(
                        ur =>
                            ur.UserId == user.Id
                            && _context.Roles.Any(r => r.Id == ur.RoleId && r.Name == "Manager"),
                        ct
                    );
                    if (isManager)
                    {
                        var activeManagers = await (
                            from u in _context.Users
                            join ur in _context.UserRoles on u.Id equals ur.UserId
                            join r in _context.Roles on ur.RoleId equals r.Id
                            where u.IsActive && r.Name == "Manager"
                            select u.Id
                        )
                            .Distinct()
                            .CountAsync(ct);
                        if (activeManagers <= 1)
                            return Conflict(
                                new { message = "Cannot deactivate the last active manager account." }
                            );
                    }
                }

                user.IsActive = request.IsActive;
                await _userManager.UpdateSecurityStampAsync(user);
                await _context.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);

                if (!user.IsActive)
                    _realtime?.RevokeUser(user.Id);

                return Ok(
                    new
                    {
                        userId = user.Id,
                        isActive = user.IsActive,
                        message = user.IsActive ? "Account activated." : "Account deactivated.",
                    }
                );
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        [HttpGet("dashboard")]
        public Task<IActionResult> Dashboard(
            [FromQuery] DateOnly? from,
            [FromQuery] DateOnly? until,
            CancellationToken ct
        ) => RunReport(() => _reports.GetDashboard(from, until, ct));

        [HttpGet("reports/appointments")]
        public Task<IActionResult> AppointmentsReport(
            [FromQuery] DateOnly? from,
            [FromQuery] DateOnly? until,
            CancellationToken ct
        ) => RunReport(() => _reports.GetAppointmentReport(from, until, ct));

        [HttpGet("reports/payments")]
        public Task<IActionResult> PaymentsReport(
            [FromQuery] DateOnly? from,
            [FromQuery] DateOnly? until,
            CancellationToken ct
        ) => RunReport(() => _reports.GetPaymentReport(from, until, ct));

        [HttpGet("reports/appointments/export")]
        public async Task<IActionResult> ExportAppointments(
            [FromQuery] string format,
            [FromQuery] DateOnly? from,
            [FromQuery] DateOnly? until,
            CancellationToken ct
        )
        {
            try
            {
                var file = await _reports.ExportAppointments(format, from, until, ct);
                return File(file.Content, file.ContentType, file.FileName);
            }
            catch (BookingError e)
            {
                return StatusCode(e.Status, new { message = e.Message });
            }
        }

        [HttpGet("reports/payments/export")]
        public async Task<IActionResult> ExportPayments(
            [FromQuery] string format,
            [FromQuery] DateOnly? from,
            [FromQuery] DateOnly? until,
            CancellationToken ct
        )
        {
            try
            {
                var file = await _reports.ExportPayments(format, from, until, ct);
                return File(file.Content, file.ContentType, file.FileName);
            }
            catch (BookingError e)
            {
                return StatusCode(e.Status, new { message = e.Message });
            }
        }

        private async Task<IActionResult> RunReport<T>(Func<Task<T>> action)
        {
            try
            {
                return Ok(await action());
            }
            catch (BookingError e)
            {
                return StatusCode(e.Status, new { message = e.Message });
            }
        }
    }
}
