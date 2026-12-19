using System.ComponentModel.DataAnnotations;

namespace DentalClinic.Models
{
    public class Doctor
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Specialty { get; set; } = string.Empty; // Терапевт, Хирург, Ортодонт и т.д.

        [StringLength(500)]
        public string Bio { get; set; } = string.Empty; // Описание, опыт

        [Phone]
        public string Phone { get; set; } = string.Empty;

        [StringLength(200)]
        public string PhotoUrl { get; set; } = string.Empty;

        // Услуги врача (через запятую или JSON)
        public string Services { get; set; } = string.Empty;

        // Рабочее время
        public string WorkSchedule { get; set; } = string.Empty; // "Пн-Пт: 9:00-18:00"

        public bool IsActive { get; set; } = true;
        // в конец класса Doctor:
        public string? AspNetUserId { get; set; }   // ← ссылка на AspNetUsers.Id
    }


}