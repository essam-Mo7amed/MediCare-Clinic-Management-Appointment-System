namespace DepiProject.Model
{
    public class Patient
    {
        public int PatientId { get; set; }

        public string? UserId { get; set; }

        public string FullName { get; set; } = null!;

        public string? PhoneNumber { get; set; }

        public string? Email { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsActive { get; set; } = true;

        public User? User { get; set; }
    }
}
