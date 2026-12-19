using Microsoft.AspNetCore.Identity;

namespace DentalClinic.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;
        public string? Specialization { get; set; }

        // ❌ УДАЛЕНЫ все коллекции навигации — они создают теневые FK
        // public ICollection<Appointment> PatientAppointments { get; set; }
        // public ICollection<Appointment> DentistAppointments { get; set; }
        // public ICollection<Notification> Notifications { get; set; }
        // public ICollection<ChatMessage> ChatMessages { get; set; }
    }
}