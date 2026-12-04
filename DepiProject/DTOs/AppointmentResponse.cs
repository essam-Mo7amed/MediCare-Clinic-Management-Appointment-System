using DepiProject.Model.Enums;

namespace DepiProject.DTOs
{
    public class AppointmentResponse
    {
        public int AppointmentId { get; set; }

        public int DoctorId { get; set; }

        public int PatientId { get; set; }

        public DateTime StartDateTime { get; set; }

        public DateTime EndDateTime { get; set; }

        public AppointmentStatus Status { get; set; }

        public string? Notes { get; set; }
    }
}