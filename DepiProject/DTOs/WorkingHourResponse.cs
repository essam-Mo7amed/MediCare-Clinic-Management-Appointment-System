
namespace DepiProject.DTOs
{
    public class WorkingHourResponse
    {
        public int WorkingHourId { get; set; }

        public int DoctorId { get; set; }

        public DayOfWeek DayOfWeek { get; set; }

        public string DayName => DayOfWeek.ToString();

        public TimeSpan StartTime { get; set; }

        public TimeSpan EndTime { get; set; }
    }
}
