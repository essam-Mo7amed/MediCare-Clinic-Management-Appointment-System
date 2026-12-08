
namespace DepiProject.Model
{
    public class WorkingHour
    {
        public int WorkingHourId { get; set; }

        public int DoctorId { get; set; }

        public DayOfWeek DayOfWeek { get; set; }

        public TimeSpan StartTime { get; set; }

        public TimeSpan EndTime { get; set; }

        public Doctor Doctor { get; set; } = null!;
    }
}

