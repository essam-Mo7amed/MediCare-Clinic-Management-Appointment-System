using System.ComponentModel.DataAnnotations;

namespace DepiProject.DTOs
{
    public class DoctorAvailabilityRequest
    {
        [Required]
        public DateTime Date { get; set; }

        [Range(5, 240)]
        public int SlotDurationMinutes { get; set; } = 30;
    }
}