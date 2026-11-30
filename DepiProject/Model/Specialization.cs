
namespace DepiProject.Model
{
    public class Specialization
    {
        public int SpecializationId { get; set; }

        public string Name { get; set; } = null!;

        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        // Navigation Property
        public ICollection<Doctor> Doctors { get; set; }
            = new List<Doctor>();
    }
}
