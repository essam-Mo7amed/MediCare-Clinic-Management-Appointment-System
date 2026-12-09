using Microsoft.AspNetCore.Identity;

namespace DepiProject.Model
{
    public class User : IdentityUser
    {
        public string FullName { get; set; } = null!;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
