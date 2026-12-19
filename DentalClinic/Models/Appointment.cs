using System.ComponentModel.DataAnnotations;

namespace DentalClinic.Models
{
    public class Appointment
    {
        public int Id { get; set; }

        [Required]
        public int DoctorId { get; set; }

        // ❌ УБРАТЬ [Required] — устанавливается в контроллере
        [StringLength(100)]
        public string PatientId { get; set; } = string.Empty;

        [Required]
        public DateTime AppointmentDate { get; set; }

        [Required]
        public TimeSpan AppointmentTime { get; set; }

        [Required]
        [StringLength(500)]
        public string Service { get; set; } = string.Empty;

        // ❌ УБРАТЬ [Required] — необязательное поле
        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Doctor? Doctor { get; set; }
    }

    public enum AppointmentStatus
    {
        Pending,
        Confirmed,
        Cancelled,
        Completed
    }
}