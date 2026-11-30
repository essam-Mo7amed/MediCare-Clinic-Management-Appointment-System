
using System.ComponentModel.DataAnnotations;

namespace DepiProject.DTOs
{
    public class CreateReceptionistRequest
    {
        [Required]
        public string FullName { get; set; } = null!;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = null!;

        [Required]
        [MinLength(8)]
        public string Password { get; set; } = null!;

        public string? PhoneNumber { get; set; }
    }
}
