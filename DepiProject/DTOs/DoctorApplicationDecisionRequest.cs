
using System.ComponentModel.DataAnnotations;

namespace DepiProject.DTOs
{
    public class DoctorApplicationDecisionRequest
    {
        [Required]
        public bool IsApproved { get; set; }

        public string? RejectionReason { get; set; }
    }
}
