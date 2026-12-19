using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DentalClinic.Data;
using DentalClinic.Models;
using System.Security.Claims;

namespace DentalClinic.Controllers
{
    [Authorize(Roles = "Dentist")]
    public class DentistController : Controller
    {
        private readonly ApplicationDbContext _context;
        public DentistController(ApplicationDbContext ctx) => _context = ctx;

        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "";

            // Мои карточки врачей
            var myDoctorIds = await _context.Doctors
                .Where(d => d.AspNetUserId == userId).Select(d => d.Id).ToListAsync();

            // Если привязки нет — показываем все (для тестового dentist@clinic.ru)
            if (myDoctorIds.Count == 0)
            {
                var doc = await _context.Doctors.FirstOrDefaultAsync();
                if (doc != null) myDoctorIds = new List<int> { doc.Id };
            }

            var today = DateTime.Today;
            var weekEnd = today.AddDays(7);

            var todayCount = await _context.Appointments
                .CountAsync(a => myDoctorIds.Contains(a.DoctorId) && a.AppointmentDate == today);

            var weekCount = await _context.Appointments
                .CountAsync(a => myDoctorIds.Contains(a.DoctorId)
                              && a.AppointmentDate >= today && a.AppointmentDate < weekEnd);

            var pendingCount = await _context.Appointments
                .CountAsync(a => myDoctorIds.Contains(a.DoctorId) && a.Status == AppointmentStatus.Pending);

            var recent = await _context.Appointments
                .Include(a => a.Doctor)
                .Where(a => myDoctorIds.Contains(a.DoctorId) && a.AppointmentDate >= today)
                .OrderBy(a => a.AppointmentDate).ThenBy(a => a.AppointmentTime)
                .Take(5)
                .ToListAsync();

            var pids = recent.Select(a => a.PatientId).Distinct().ToList();
            var names = await _context.Users
                .Where(u => pids.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.FullName ?? u.Email);

            ViewBag.TodayCount = todayCount;
            ViewBag.WeekCount = weekCount;
            ViewBag.TotalPending = pendingCount;
            ViewBag.RecentAppointments = recent;
            ViewBag.PatientNames = names;

            return View();
        }

        public async Task<IActionResult> Appointments()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "";
            var myDoctorIds = await _context.Doctors
                .Where(d => d.AspNetUserId == userId).Select(d => d.Id).ToListAsync();

            if (myDoctorIds.Count == 0)
            {
                var doc = await _context.Doctors.FirstOrDefaultAsync();
                if (doc != null) myDoctorIds = new List<int> { doc.Id };
            }

            var appts = await _context.Appointments
                .Include(a => a.Doctor)
                .Where(a => myDoctorIds.Contains(a.DoctorId))
                .OrderByDescending(a => a.AppointmentDate).ThenBy(a => a.AppointmentTime)
                .ToListAsync();

            var pids = appts.Select(a => a.PatientId).Distinct().ToList();
            var names = await _context.Users
                .Where(u => pids.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.FullName ?? u.Email);
            ViewBag.PatientNames = names;

            return View(appts);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirm(int id)
        {
            var a = await _context.Appointments.FindAsync(id);
            if (a != null) { a.Status = AppointmentStatus.Confirmed; await _context.SaveChangesAsync(); }
            TempData["SuccessMessage"] = "Запись подтверждена";
            return RedirectToAction("Appointments");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int id)
        {
            var a = await _context.Appointments.FindAsync(id);
            if (a != null) { a.Status = AppointmentStatus.Completed; await _context.SaveChangesAsync(); }
            TempData["SuccessMessage"] = "Запись завершена";
            return RedirectToAction("Appointments");
        }

        public IActionResult Schedule() => View();
        public IActionResult Patients() => View();
        public IActionResult Profile() => View();
    }
}