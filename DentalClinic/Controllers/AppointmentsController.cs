using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DentalClinic.Data;
using DentalClinic.Models;

namespace DentalClinic.Controllers
{
    [Authorize(Roles = "Patient")]
    public class AppointmentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AppointmentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Appointments/Create
        [HttpGet]
        public async Task<IActionResult> Create(int? doctorId)
        {
            var doctors = await _context.Doctors
                .Where(d => d.IsActive)
                .OrderBy(d => d.Specialty)
                .ThenBy(d => d.FullName)
                .ToListAsync();

            ViewBag.Doctors = doctors;
            ViewBag.SelectedDoctorId = doctorId;

            // Группировка врачей по специализации
            ViewBag.DoctorsBySpecialty = doctors
                .GroupBy(d => d.Specialty)
                .ToDictionary(g => g.Key, g => g.ToList());

            return View();
        }

        // POST: Appointments/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Appointment model)
        {
            if (ModelState.IsValid)
            {
                var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return RedirectToAction("Login", "Account");
                }

                // Проверка, что время не в прошлом
                var appointmentDateTime = model.AppointmentDate.Date + model.AppointmentTime;
                if (appointmentDateTime <= DateTime.Now)
                {
                    ModelState.AddModelError("AppointmentTime", "Нельзя записаться на прошедшее время");
                }

                // Проверка, что время в рабочее (9:00 - 18:00)
                if (model.AppointmentTime.Hours < 9 || model.AppointmentTime.Hours >= 18)
                {
                    ModelState.AddModelError("AppointmentTime", "Приём доступен с 9:00 до 18:00");
                }

                if (ModelState.IsValid)
                {
                    model.PatientId = userId;
                    model.Status = AppointmentStatus.Pending;
                    model.CreatedAt = DateTime.UtcNow;

                    _context.Appointments.Add(model);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Вы успешно записаны на приём! Ожидайте подтверждения.";
                    return RedirectToAction("Index", "Home");
                }
            }

            // Если ошибка - перезагружаем список врачей
            var doctors = await _context.Doctors
                .Where(d => d.IsActive)
                .OrderBy(d => d.Specialty)
                .ThenBy(d => d.FullName)
                .ToListAsync();

            ViewBag.Doctors = doctors;
            ViewBag.DoctorsBySpecialty = doctors
                .GroupBy(d => d.Specialty)
                .ToDictionary(g => g.Key, g => g.ToList());

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> MyAppointments()
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var appointments = await _context.Appointments
                .Include(a => a.Doctor)  // ✅ оставляем
                                         // .Include(a => a.Patient)  // ❌ УДАЛИТЬ эту строку, если есть
                .Where(a => a.PatientId == userId)
                .OrderByDescending(a => a.AppointmentDate)
                .ThenBy(a => a.AppointmentTime)
                .ToListAsync();

            return View(appointments);
        }

        // POST: Appointments/Cancel
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.Id == id && a.PatientId == userId);

            if (appointment == null)
            {
                return NotFound();
            }

            if (appointment.Status == AppointmentStatus.Completed)
            {
                TempData["ErrorMessage"] = "Нельзя отменить завершённый приём";
                return RedirectToAction("MyAppointments");
            }

            appointment.Status = AppointmentStatus.Cancelled;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Запись отменена";
            return RedirectToAction("MyAppointments");
        }
    }
}
