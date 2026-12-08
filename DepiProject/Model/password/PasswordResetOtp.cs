
namespace DepiProject.Model
{
    public class PasswordResetOtp
    {
        public int Id { get; set; }

        public string UserId { get; set; } = null!;

        public Guid RequestId { get; set; }

        public string OtpHash { get; set; } = null!;

        public DateTime ExpiresAtUtc { get; set; }

        public DateTime LastSentAtUtc { get; set; }

        public int FailedAttempts { get; set; } = 0;

        public bool OtpConsumed { get; set; } = false;

        public DateTime? VerifiedAtUtc { get; set; }

        public DateTime? ResetTokenExpiresAtUtc { get; set; }

        public bool ResetUsed { get; set; } = false;

        public User User { get; set; } = null!;
    }
}
