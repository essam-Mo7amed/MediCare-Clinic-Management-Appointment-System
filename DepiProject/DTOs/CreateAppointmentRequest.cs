using System.ComponentModel.DataAnnotations;

namespace DepiProject.DTOs
{
    public class CreateAppointmentRequest
    {
        [Required]
        public int DoctorId { get; set; }

        [Required]
        public int PatientId { get; set; }

        [Required]
        public DateTime StartDateTime { get; set; }

        [Required]
        public DateTime EndDateTime { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }
    }
}