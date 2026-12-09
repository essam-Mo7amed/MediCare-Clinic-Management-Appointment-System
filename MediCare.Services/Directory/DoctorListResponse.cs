namespace MediCare.Services.Directory
{
    public class DoctorListResponse
    {
        public int DoctorId { get; set; }
        public string DisplayName { get; set; } = null!;
        public string SpecializationName { get; set; } = null!;
        public string City { get; set; } = null!;
        public string? ProfileImageKey { get; set; }
    }
}
