using System.ComponentModel.DataAnnotations;

namespace DepiProject.DTOs
{
    public class CreateSpecializationRequest
    {
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = null!;

        [MaxLength(500)]
        public string? Description { get; set; }
    }
}
