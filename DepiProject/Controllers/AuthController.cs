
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
using System.Security.Cryptography;
using System.Text;

namespace DepiProject.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<User> _userManager;
        private readonly DepiDbContext _context;
        private readonly IEmailService _emailService;
        private readonly IConfiguration _configuration;

        public AuthController(
            UserManager<User> userManager,
            DepiDbContext context,
            IEmailService emailService,
            IConfiguration configuration)
        {
            _userManager = userManager;
            _context = context;
            _emailService = emailService;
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
                    City = dto.City.Trim(),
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

            var passwordValid = await _userManager.CheckPasswordAsync(
                user, dto.Password);

            if (!passwordValid)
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

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword(
            ForgotPasswordRequest dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);

            // Do not reveal whether the email exists.
            if (user == null || !user.IsActive)
            {
                return Ok(new
                {
                    Message = "If this email is registered, an OTP will be sent."
                });
            }

            var now = DateTime.UtcNow;

            // Invalidate previous reset requests.
            var oldRequests = await _context.PasswordResetOtps
                .Where(x => x.UserId == user.Id && !x.ResetUsed)
                .ToListAsync();

            foreach (var oldRequest in oldRequests)
            {
                oldRequest.OtpConsumed = true;
                oldRequest.ResetUsed = true;
            }

            var otp = GenerateOtp();
            var requestId = Guid.NewGuid();

            var otpRecord = new PasswordResetOtp
            {
                UserId = user.Id,
                RequestId = requestId,
                OtpHash = HashOtp(otp),
                ExpiresAtUtc = now.AddMinutes(5),
                LastSentAtUtc = now,
                FailedAttempts = 0,
                OtpConsumed = false,
                ResetUsed = false
            };

            _context.PasswordResetOtps.Add(otpRecord);

            try
            {
                await _emailService.SendOtpAsync(user.Email!, otp);
                await _context.SaveChangesAsync();
            }
            catch
            {
                return StatusCode(500, new
                {
                    Message = "Unable to send OTP. Please try again later."
                });
            }

            return Ok(new
            {
                Message = "If this email is registered, an OTP will be sent.",
                RequestId = requestId,
                ExpiresInMinutes = 5
            });
        }

        // ====================================
        // 5. Resend OTP
        // ====================================

        [HttpPost("resend-otp")]
        public async Task<IActionResult> ResendOtp(
            ResendOtpRequest dto)
        {
            var otpRecord = await _context.PasswordResetOtps
                .Include(x => x.User)
                .FirstOrDefaultAsync(x => x.RequestId == dto.RequestId);

            if (otpRecord == null ||
                otpRecord.ResetUsed ||
                !otpRecord.User.IsActive)
            {
                return BadRequest(new
                {
                    Message = "Invalid or expired request."
                });
            }

            var now = DateTime.UtcNow;

            var secondsSinceLastSend =
                (now - otpRecord.LastSentAtUtc).TotalSeconds;

            if (secondsSinceLastSend < 60)
            {
                var remainingSeconds =
                    (int)Math.Ceiling(60 - secondsSinceLastSend);

                return BadRequest(new
                {
                    Message = "Please wait before requesting another OTP.",
                    RetryAfterSeconds = remainingSeconds
                });
            }

            var otp = GenerateOtp();

            otpRecord.OtpHash = HashOtp(otp);
            otpRecord.ExpiresAtUtc = now.AddMinutes(5);
            otpRecord.LastSentAtUtc = now;
            otpRecord.FailedAttempts = 0;
            otpRecord.OtpConsumed = false;
            otpRecord.VerifiedAtUtc = null;
            otpRecord.ResetTokenExpiresAtUtc = null;

            try
            {
                await _emailService.SendOtpAsync(
                    otpRecord.User.Email!, otp);

                await _context.SaveChangesAsync();
            }
            catch
            {
                return StatusCode(500, new
                {
                    Message = "Unable to resend OTP. Please try again later."
                });
            }

            return Ok(new
            {
                Message = "A new OTP has been sent successfully.",
                RequestId = otpRecord.RequestId,
                ExpiresInMinutes = 5
            });
        }

        // ====================================
        // 6. Verify OTP
        // ====================================

        [HttpPost("verify-otp")]
        public async Task<IActionResult> VerifyOtp(
            VerifyOtpRequest dto)
        {
            var otpRecord = await _context.PasswordResetOtps
                .Include(x => x.User)
                .FirstOrDefaultAsync(x => x.RequestId == dto.RequestId);

            if (otpRecord == null ||
                otpRecord.ResetUsed ||
                !otpRecord.User.IsActive)
            {
                return BadRequest(new
                {
                    Message = "Invalid or expired request."
                });
            }

            if (otpRecord.OtpConsumed ||
                otpRecord.ExpiresAtUtc <= DateTime.UtcNow)
            {
                return BadRequest(new
                {
                    Message = "OTP has expired or has already been used."
                });
            }

            if (otpRecord.FailedAttempts >= 5)
            {
                otpRecord.OtpConsumed = true;
                await _context.SaveChangesAsync();

                return BadRequest(new
                {
                    Message = "Maximum OTP attempts exceeded. Please request a new OTP."
                });
            }

            var submittedHash = HashOtp(dto.Otp);

            if (!FixedTimeEquals(
                submittedHash, otpRecord.OtpHash))
            {
                otpRecord.FailedAttempts++;

                if (otpRecord.FailedAttempts >= 5)
                {
                    otpRecord.OtpConsumed = true;
                }

                await _context.SaveChangesAsync();

                return BadRequest(new
                {
                    Message = "Invalid OTP.",
                    RemainingAttempts = Math.Max(
                        0, 5 - otpRecord.FailedAttempts)
                });
            }

            otpRecord.OtpConsumed = true;
            otpRecord.VerifiedAtUtc = DateTime.UtcNow;
            otpRecord.ResetTokenExpiresAtUtc =
                DateTime.UtcNow.AddMinutes(10);

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "OTP verified successfully.",
                RequestId = otpRecord.RequestId,
                ResetTokenExpiresInMinutes = 10
            });
        }

        // ====================================
        // 7. Reset Password
        // ====================================

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(
            ResetPasswordRequest dto)
        {
            var otpRecord = await _context.PasswordResetOtps
                .Include(x => x.User)
                .FirstOrDefaultAsync(x => x.RequestId == dto.RequestId);

            if (otpRecord == null ||
                otpRecord.ResetUsed ||
                otpRecord.VerifiedAtUtc == null ||
                otpRecord.ResetTokenExpiresAtUtc == null ||
                otpRecord.ResetTokenExpiresAtUtc <= DateTime.UtcNow ||
                !otpRecord.User.IsActive)
            {
                return BadRequest(new
                {
                    Message = "Invalid or expired password reset request."
                });
            }

            var resetToken =
                await _userManager.GeneratePasswordResetTokenAsync(
                    otpRecord.User);

            var result = await _userManager.ResetPasswordAsync(
                otpRecord.User,
                resetToken,
                dto.NewPassword);

            if (!result.Succeeded)
            {
                return BadRequest(new
                {
                    Errors = result.Errors.Select(e => e.Description)
                });
            }

            otpRecord.ResetUsed = true;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Password has been reset successfully."
            });
        }

        // ====================================
        // Helper Methods
        // ====================================

        private string GenerateOtp()
        {
            return RandomNumberGenerator
                .GetInt32(0, 1_000_000)
                .ToString("D6");
        }

        private string HashOtp(string otp)
        {
            var key = _configuration["Otp:HashKey"];

            if (string.IsNullOrWhiteSpace(key))
            {
                throw new InvalidOperationException(
                    "OTP HashKey is not configured.");
            }

            using var hmac = new HMACSHA256(
                Encoding.UTF8.GetBytes(key));

            var hash = hmac.ComputeHash(
                Encoding.UTF8.GetBytes(otp));

            return Convert.ToHexString(hash);
        }

        private bool FixedTimeEquals(string first, string second)
        {
            try
            {
                var firstBytes = Convert.FromHexString(first);
                var secondBytes = Convert.FromHexString(second);

                return CryptographicOperations.FixedTimeEquals(
                    firstBytes, secondBytes);
            }
            catch
            {
                return false;
            }
        }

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
