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
    [Route("api/Manager")]
    [ApiController]
    [Authorize(Roles = "Manager")]
    public class AdministrationController(
        UserManager<User> _userManager, DepiDbContext _context,
        AdminReportService _reports, INotificationRealtimePublisher _realtime) : ControllerBase
    {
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
