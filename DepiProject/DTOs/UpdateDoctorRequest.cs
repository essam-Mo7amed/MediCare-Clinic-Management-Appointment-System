using System.ComponentModel.DataAnnotations;

namespace DepiProject.DTOs
{
    public class UpdateDoctorRequest
    {
        [Required]
        [MaxLength(100)]
        public string DisplayName { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        public string City { get; set; } = null!;

        [Required]
        public int SpecializationId { get; set; }

        [MaxLength(500)]
        public string? ProfileImageKey { get; set; }
    }
}