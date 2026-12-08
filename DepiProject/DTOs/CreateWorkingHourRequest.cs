
using System.ComponentModel.DataAnnotations;

namespace DepiProject.DTOs
{
    public class CreateWorkingHourRequest
    {
        [Required]
        public DayOfWeek DayOfWeek { get; set; }

        [Required]
        public TimeSpan StartTime { get; set; }

        [Required]
        public TimeSpan EndTime { get; set; }
    }
}
