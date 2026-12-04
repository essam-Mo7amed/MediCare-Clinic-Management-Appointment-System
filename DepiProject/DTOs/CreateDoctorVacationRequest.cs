using System.ComponentModel.DataAnnotations;

namespace DepiProject.DTOs
{
    public class CreateDoctorVacationRequest
    {
        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime EndDate { get; set; }

        [MaxLength(500)]
        public string? Reason { get; set; }
    }
}
