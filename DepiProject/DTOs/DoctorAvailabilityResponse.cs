namespace DepiProject.DTOs
{
    public class DoctorAvailabilityResponse
    {
        public int DoctorId { get; set; }

        public DateTime Date { get; set; }

        public bool IsAvailable { get; set; }

        public List<AvailableTimeSlot> AvailableSlots { get; set; }
            = new List<AvailableTimeSlot>();
    }

    public class AvailableTimeSlot
    {
        public DateTime StartDateTime { get; set; }

        public DateTime EndDateTime { get; set; }
    }
}