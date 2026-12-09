using DepiProject.Model;

namespace MediCare.Data.Scheduling;

public sealed class AppointmentType
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
}
public sealed class DoctorOffering
{
    public int DoctorId { get; set; }
    public int TypeId { get; set; }
    public AppointmentType Type { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
    public int DurationMinutes { get; set; }
    public decimal Fee { get; set; }
    public bool Active { get; set; }
    public string Currency { get; set; } = null!;
}
public sealed class DoctorBreak
{
    public int Id { get; set; }
    public int DoctorId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
}
