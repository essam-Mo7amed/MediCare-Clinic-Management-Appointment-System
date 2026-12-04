namespace DepiProject.DTOs
{
    public class DoctorVacationResponse
    {
        public int DoctorVacationId { get; set; }

        public int DoctorId { get; set; }

        public DateTime StartDate { get; set; }

        public DateTime EndDate { get; set; }

        public string? Reason { get; set; }
    }
}