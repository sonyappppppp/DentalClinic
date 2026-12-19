using Microsoft.AspNetCore.Identity;

namespace DentalClinic.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;
        public string? Specialization { get; set; }
        public DateTime? DateOfBirth { get; set; }   // ← ДОБАВЛЕНО
    }
}