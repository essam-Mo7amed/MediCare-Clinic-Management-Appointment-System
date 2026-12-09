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

    internal static async Task ValidateAsync(TokenValidatedContext context)
    {
        var principal = context.Principal!;
        var id = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var db = context.HttpContext.RequestServices.GetRequiredService<DepiDbContext>();
        var account = await db.Users.Where(u => u.Id == id && u.IsActive).Select(u => new
        {
            u.SecurityStamp,
            Roles = db.UserRoles.Where(r => r.UserId == u.Id).Join(db.Roles, r => r.RoleId, r => r.Id, (ur, r) => r.Name!).ToList(),
            DoctorActive = db.Doctors.Any(d => d.UserId == u.Id && d.IsActive && d.ApprovalStatus == DoctorApprovalStatus.Approved),
            PatientActive = db.Patients.Any(p => p.UserId == u.Id && p.IsActive)
        }).SingleOrDefaultAsync(context.HttpContext.RequestAborted);
        var roles = principal.FindAll(ClaimTypes.Role).Select(c => c.Value).ToHashSet(StringComparer.Ordinal);
        if (account?.SecurityStamp == null || Version(account.SecurityStamp) != principal.FindFirstValue(VersionClaim) ||
            !roles.SetEquals(account.Roles) || (roles.Contains("Doctor") && !account.DoctorActive) ||
            (roles.Contains("Patient") && !account.PatientActive))
            context.Fail("Session is no longer authorized.");
    }
}
