
using DepiProject.Data;
using DepiProject.DTOs;
using DepiProject.DTOs.Auth;
using DepiProject.Model;
using DepiProject.Model.Enums;
using DepiProject.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MediCare.Services.Security;
using Microsoft.AspNetCore.RateLimiting;
using System.Text;

namespace DepiProject.Controllers
{
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<User> _userManager;
        private readonly DepiDbContext _context;
        private readonly SignInManager<User> _signIn;
        private readonly IConfiguration _configuration;

        public AuthController(
            UserManager<User> userManager,
            DepiDbContext context,
            SignInManager<User> signIn,
            IConfiguration configuration)
        {
            _userManager = userManager;
            _context = context;
            _signIn = signIn;
            _configuration = configuration;
        }

        // ====================================
        // 1. Patient Registration
        // ====================================

        [HttpPost("register-patient")]
        public async Task<IActionResult> RegisterPatient(
            PatientRegisterDto dto)
        {
            var existingUser = await _userManager.FindByEmailAsync(dto.Email);

            if (existingUser != null)
            {
                return BadRequest(new
                {
                    Message = "This email is already registered."
                });
            }

            using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                var user = new User
                {
                    FullName = dto.FullName,
                    UserName = dto.Email,
                    Email = dto.Email,
                    PhoneNumber = dto.PhoneNumber,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                };

                var createResult = await _userManager.CreateAsync(
                    user, dto.Password);

                if (!createResult.Succeeded)
                {
                    await transaction.RollbackAsync();

                    return BadRequest(new
                    {
                        Errors = createResult.Errors.Select(e => e.Description)
                    });
                }

                var roleResult = await _userManager.AddToRoleAsync(
                    user, "Patient");

                if (!roleResult.Succeeded)
                {
                    await transaction.RollbackAsync();

                    return BadRequest(new
                    {
                        Errors = roleResult.Errors.Select(e => e.Description)
                    });
                }

                var patient = new Patient
                {
                    UserId = user.Id,
                    FullName = dto.FullName,
                    Email = dto.Email,
                    PhoneNumber = dto.PhoneNumber,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                };

                _context.Patients.Add(patient);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new
                {
                    Message = "Patient registered successfully.",
                    UserId = user.Id,
                    PatientId = patient.PatientId
                });
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // ====================================
        // 2. Doctor Application
        // ====================================

        [HttpPost("apply-doctor")]
        public async Task<IActionResult> ApplyDoctor(
            DoctorRegisterDto dto)
        {
            var existingUser = await _userManager.FindByEmailAsync(dto.Email);

            if (existingUser != null)
            {
                return BadRequest(new
                {
                    Message = "This email is already registered."
                });
            }

            if (await _context.Doctors.AnyAsync(d => d.User.PhoneNumber == dto.PhoneNumber))
            {
                return BadRequest(new { Message = "This phone number is already registered." });
            }

            var specialization = await _context.Specializations
                .FirstOrDefaultAsync(s =>
                    s.SpecializationId == dto.SpecializationId &&
                    s.IsActive);

            if (specialization == null)
            {
                return BadRequest(new
                {
                    Message = "Invalid specialization."
                });
            }

            using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                var user = new User
                {
                    FullName = dto.DisplayName,
                    UserName = dto.Email,
                    Email = dto.Email,
                    PhoneNumber = dto.PhoneNumber,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                };

                var createResult = await _userManager.CreateAsync(
                    user, dto.Password);

                if (!createResult.Succeeded)
                {
                    await transaction.RollbackAsync();

                    return BadRequest(new
                    {
                        Errors = createResult.Errors.Select(e => e.Description)
                    });
                }

                var doctor = new Doctor
                {
                    UserId = user.Id,
                    DisplayName = dto.DisplayName,
                    City = dto.City?.Trim() ?? string.Empty,
                    SpecializationId = dto.SpecializationId,
                    ApprovalStatus = DoctorApprovalStatus.Pending,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                };

                _context.Doctors.Add(doctor);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new
                {
                    Message = "Doctor application submitted successfully. Waiting for manager approval.",
                    UserId = user.Id,
                    DoctorId = doctor.DoctorId,
                    ApprovalStatus = doctor.ApprovalStatus.ToString()
                });
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // ====================================
        // 3. Login
        // ====================================

        [EnableRateLimiting("login")]
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequest dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);

            if (user == null || !user.IsActive)
            {
                return Unauthorized(new
                {
                    Message = "Invalid email or password."
                });
            }

            var signIn = await _signIn.CheckPasswordSignInAsync(user, dto.Password, lockoutOnFailure: true);
            if (signIn.IsLockedOut)
                return StatusCode(429, new { Message = "Too many attempts. Try again later." });
            if (!signIn.Succeeded)
            {
                return Unauthorized(new
                {
                    Message = "Invalid email or password."
                });
            }

            var roles = await _userManager.GetRolesAsync(user);

            // Check Doctor account
            if (roles.Contains("Doctor"))
            {
                var doctor = await _context.Doctors
                    .FirstOrDefaultAsync(d => d.UserId == user.Id);

                if (doctor == null ||
                    !doctor.IsActive ||
                    doctor.ApprovalStatus.ToString() != "Approved")
                {
                    return StatusCode(403, new
                    {
                        Message = "Your doctor account is not approved or active."
                    });
                }
            }

            // Check Patient account
            if (roles.Contains("Patient"))
            {
                var patient = await _context.Patients
                    .FirstOrDefaultAsync(p => p.UserId == user.Id);

                if (patient == null || !patient.IsActive)
                {
                    return StatusCode(403, new
                    {
                        Message = "Your patient account is not active."
                    });
                }
            }

            var allowedRoles = new[]
            {
                "Patient", "Doctor", "Manager", "Receptionist"
            };

            if (!roles.Any(role => allowedRoles.Contains(role)))
            {
                return StatusCode(403, new
                {
                    Message = "This account does not have a valid role."
                });
            }

            var token = GenerateJwtToken(user, roles);

            return Ok(new
            {
                Message = "Login successful.",
                Token = token,
                UserId = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Roles = roles
            });
        }

        // ====================================
        // 4. Forgot Password
        // ====================================

        [EnableRateLimiting("recovery")]
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest dto, [FromServices] IPasswordRecovery recovery) =>
            RecoveryAcknowledgement(await recovery.RequestAsync(dto.Email));

        [EnableRateLimiting("recovery")]
        [HttpPost("resend-otp")]
        public async Task<IActionResult> ResendOtp(ResendOtpRequest dto, [FromServices] IPasswordRecovery recovery) =>
            RecoveryAcknowledgement(await recovery.ResendAsync(dto.RequestId));

        private IActionResult RecoveryAcknowledgement(Guid requestId) => Ok(new
        {
            Message = "If this email is registered, an OTP will be sent.",
            RequestId = requestId, ExpiresInMinutes = RecoveryPolicy.CodeMinutes
        });

        [EnableRateLimiting("recovery")]
        [HttpPost("verify-otp")]
        public async Task<IActionResult> VerifyOtp(VerifyOtpRequest dto, [FromServices] IPasswordRecovery recovery)
        {
            var proof = await recovery.VerifyAsync(dto.RequestId, dto.Otp);
            return proof == null ? BadRequest(new { Message = "Invalid or expired code." }) :
                Ok(new { Message = "OTP verified successfully.", dto.RequestId, ResetProof = proof,
                    ResetTokenExpiresInMinutes = RecoveryPolicy.ProofMinutes });
        }

        [EnableRateLimiting("recovery")]
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(ResetPasswordRequest dto, [FromServices] IPasswordRecovery recovery) =>
            await recovery.ResetAsync(dto.RequestId, dto.ResetProof, dto.NewPassword)
                ? Ok(new { Message = "Password has been reset successfully." })
                : BadRequest(new { Message = "Invalid or expired proof, or password does not meet policy." });

        private string GenerateJwtToken(
            User user,
            IList<string> roles)
        {
            var key = _configuration["Jwt:Key"];
            var issuer = _configuration["Jwt:Issuer"];
            var audience = _configuration["Jwt:Audience"];

            if (string.IsNullOrWhiteSpace(key))
            {
                throw new InvalidOperationException(
                    "JWT Key is not configured.");
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(SessionValidation.VersionClaim, SessionValidation.Version(user.SecurityStamp!)),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email ?? "")
            };

            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var securityKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(key));

            var credentials = new SigningCredentials(
                securityKey, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: DateTime.UtcNow.AddHours(1),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler()
                .WriteToken(token);
        }
    }
}
