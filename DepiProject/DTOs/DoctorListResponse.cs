namespace DepiProject.DTOs
{
    public class DoctorListResponse
    {
        public int DoctorId { get; set; }
        public string DisplayName { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string? PhoneNumber { get; set; }
        public string SpecializationName { get; set; } = null!;
        public string City { get; set; } = null!;
        public string? ProfileImageKey { get; set; }
    }
}
