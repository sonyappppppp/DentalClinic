using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DentalClinic.Data;
using DentalClinic.Models;
using System.Security.Claims;

namespace DentalClinic.Controllers
{
    [Authorize(Roles = "Patient")]
    public class AppointmentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        public AppointmentsController(ApplicationDbContext context) => _context = context;

        private string CurrentUserId =>
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "";

        [HttpGet]
        public async Task<IActionResult> Create(int? doctorId)
        {
            var doctors = await _context.Doctors.Where(d => d.IsActive)
                .OrderBy(d => d.Specialty).ThenBy(d => d.FullName).ToListAsync();

            if (doctors.Count == 0)
                Console.WriteLine("=== WARNING: таблица Doctors ПУСТА ===");

            ViewBag.DoctorsBySpecialty = doctors.GroupBy(d => d.Specialty)
                .ToDictionary(g => g.Key, g => g.ToList());
            if (doctorId.HasValue)
                ViewBag.SelectedDoctorId = doctorId.Value;

            return View(new Appointment { DoctorId = doctorId ?? 0 });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Appointment model)
        {
            Console.WriteLine($"=== POST Create: DoctorId={model.DoctorId}, Date={model.AppointmentDate:O}, Time={model.AppointmentTime}, Service='{model.Service}' ===");
            foreach (var k in ModelState.Keys)
                foreach (var e in ModelState[k].Errors)
                    Console.WriteLine($"=== ModelState ERROR [{k}]: {e.ErrorMessage} ===");

            if (!ModelState.IsValid)
            {
                var doctors = await _context.Doctors.Where(d => d.IsActive)
                    .OrderBy(d => d.Specialty).ToListAsync();
                ViewBag.DoctorsBySpecialty = doctors.GroupBy(d => d.Specialty)
                    .ToDictionary(g => g.Key, g => g.ToList());
                return View(model);
            }

            var userId = CurrentUserId;
            if (string.IsNullOrEmpty(userId)) return RedirectToAction("Login", "Account");

            var dt = model.AppointmentDate.Date + model.AppointmentTime;
            if (dt <= DateTime.Now)
                ModelState.AddModelError("AppointmentTime", "Нельзя записаться в прошлое");
            if (model.AppointmentTime.Hours < 9 || model.AppointmentTime.Hours >= 18)
                ModelState.AddModelError("AppointmentTime", "Приём с 9:00 до 18:00");

            if (!ModelState.IsValid)
            {
                var doctors = await _context.Doctors.Where(d => d.IsActive)
                    .OrderBy(d => d.Specialty).ToListAsync();
                ViewBag.DoctorsBySpecialty = doctors.GroupBy(d => d.Specialty)
                    .ToDictionary(g => g.Key, g => g.ToList());
                return View(model);
            }

            model.PatientId = userId;
            model.Status = AppointmentStatus.Pending;
            model.CreatedAt = DateTime.UtcNow;
            _context.Appointments.Add(model);
            await _context.SaveChangesAsync();
            Console.WriteLine($"=== ✅ Appointment saved, Id={model.Id}, PatientId={userId} ===");

            TempData["SuccessMessage"] = "Вы записаны! Ожидайте подтверждения.";
            return RedirectToAction("MyAppointments");
        }

        [HttpGet]
        public async Task<IActionResult> MyAppointments()
        {
            var userId = CurrentUserId;
            Console.WriteLine($"=== MyAppointments userId = [{userId}] ===");

            var all = await _context.Appointments.CountAsync();
            var mine = await _context.Appointments.CountAsync(a => a.PatientId == userId);
            Console.WriteLine($"=== Всего записей: {all}, моих: {mine} ===");

            var list = await _context.Appointments
                .Include(a => a.Doctor)
                .Where(a => a.PatientId == userId)
                .OrderByDescending(a => a.AppointmentDate).ThenBy(a => a.AppointmentTime)
                .ToListAsync();
            return View(list);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var appt = await _context.Appointments
                .FirstOrDefaultAsync(a => a.Id == id && a.PatientId == CurrentUserId);
            if (appt == null) return NotFound();
            if (appt.Status == AppointmentStatus.Completed)
            { TempData["ErrorMessage"] = "Нельзя отменить завершённый приём"; return RedirectToAction("MyAppointments"); }
            appt.Status = AppointmentStatus.Cancelled;
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Запись отменена";
            return RedirectToAction("MyAppointments");
        }
    }
}