
using System.ComponentModel.DataAnnotations;

namespace DepiProject.DTOs.Auth
{
    public class ResetPasswordRequest
    {
        [Required]
        public Guid RequestId { get; set; }

        [Required]
        [MaxLength(2048)]
        public string ResetProof { get; set; } = null!;

        [Required]
        [MinLength(8)]
        public string NewPassword { get; set; } = null!;

        [Required]
        [Compare(nameof(NewPassword))]
        public string ConfirmPassword { get; set; } = null!;
    }
}
