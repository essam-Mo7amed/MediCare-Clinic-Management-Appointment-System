
using System.ComponentModel.DataAnnotations;

namespace DepiProject.DTOs.Auth
{
    public class ResendOtpRequest
    {
        [Required]
        public Guid RequestId { get; set; }
    }
}
