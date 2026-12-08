
using System.ComponentModel.DataAnnotations;

namespace DepiProject.DTOs.Auth
{
    public class ForgotPasswordRequest
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = null!;
    }
}
