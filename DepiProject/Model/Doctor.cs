using DepiProject.Model.Enums;

namespace DepiProject.Model
{
    public class Doctor
    {
        public int DoctorId { get; set; }

        public string UserId { get; set; } = null!;

        public string DisplayName { get; set; } = null!;

        public int SpecializationId { get; set; }

        public DoctorApprovalStatus ApprovalStatus { get; set; }
            = DoctorApprovalStatus.Pending;


        public DateTime? ReviewedAt { get; set; }

        public string? ReviewedByUserId { get; set; }

        public string? RejectionReason { get; set; }

        public User? ReviewedByManager { get; set; }

        public string? ProfileImageKey { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsActive { get; set; } = true;

        public User User { get; set; } = null!;

        public Specialization Specialization { get; set; } = null!;

        public string City { get; set; } = string.Empty;
    }
}
