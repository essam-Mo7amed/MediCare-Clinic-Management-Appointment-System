using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using DepiProject.Data;
using DepiProject.Model.Enums;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;

namespace DepiProject.Services;

internal static class SessionValidation
{
    internal const string VersionClaim = "session_version";
    internal static string Version(string stamp) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(stamp)));

    internal sealed record AccountState(string? SecurityStamp, List<string> Roles, bool DoctorActive, bool PatientActive)
    {
        internal bool Allows(ClaimsPrincipal principal)
        {
            var roles = principal.FindAll(ClaimTypes.Role).Select(c => c.Value).ToHashSet(StringComparer.Ordinal);
            return SecurityStamp != null && Version(SecurityStamp) == principal.FindFirstValue(VersionClaim)
                && roles.SetEquals(Roles) && (!roles.Contains("Doctor") || DoctorActive)
                && (!roles.Contains("Patient") || PatientActive);
        }
    }

    internal static async Task<AccountState?> CurrentAsync(DepiDbContext db, string? id, CancellationToken ct)
    {
        return await db.Users.Where(u => u.Id == id && u.IsActive).Select(u => new AccountState(
            u.SecurityStamp,
            db.UserRoles.Where(r => r.UserId == u.Id).Join(db.Roles, r => r.RoleId, r => r.Id, (ur, r) => r.Name!).ToList(),
            db.Doctors.Any(d => d.UserId == u.Id && d.IsActive && d.ApprovalStatus == DoctorApprovalStatus.Approved),
            db.Patients.Any(p => p.UserId == u.Id && p.IsActive)
        )).SingleOrDefaultAsync(ct);
    }

    internal static async Task ValidateAsync(TokenValidatedContext context)
    {
        var principal = context.Principal!;
        var db = context.HttpContext.RequestServices.GetRequiredService<DepiDbContext>();
        var account = await CurrentAsync(db, principal.FindFirstValue(ClaimTypes.NameIdentifier), context.HttpContext.RequestAborted);
        if (account?.Allows(principal) != true) context.Fail("Session is no longer authorized.");
    }
}
