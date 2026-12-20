using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DentalClinic.Data;
using DentalClinic.Models;

namespace DentalClinic.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(ApplicationDbContext ctx, UserManager<ApplicationUser> userManager)
        {
            _context = ctx;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var users = await _userManager.GetUsersInRoleAsync("Patient");
            var doctors = await _context.Doctors.CountAsync();
            var appts = await _context.Appointments.CountAsync();
            var pending = await _context.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending);

            var recent = await _context.Appointments
                .Include(a => a.Doctor)
                .OrderByDescending(a => a.CreatedAt)
                .Take(10).ToListAsync();

            var pids = recent.Select(a => a.PatientId).Distinct().ToList();
            var names = await _context.Users
                .Where(u => pids.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.FullName ?? u.Email);

            ViewBag.PatientCount = users.Count();
            ViewBag.DoctorCount = doctors;
            ViewBag.ApptCount = appts;
            ViewBag.PendingCount = pending;
            ViewBag.PatientNames = names;

            return View(recent);
        }

        // ===== ПАЦИЕНТЫ =====
        public async Task<IActionResult> Patients()
        {
            var patients = await _userManager.GetUsersInRoleAsync("Patient");

            // Считаем записи каждого пациента
            var patientIds = patients.Select(p => p.Id).ToList();
            var apptCounts = await _context.Appointments
                .Where(a => patientIds.Contains(a.PatientId))
                .GroupBy(a => a.PatientId)
                .ToDictionaryAsync(g => g.Key, g => g.Count());

            ViewBag.ApptCounts = apptCounts;
            ViewBag.TotalPatients = patients.Count;

            return View(patients);
        }

        // ===== ВРАЧИ =====
        public async Task<IActionResult> Doctors()
        {
            var doctors = await _context.Doctors.ToListAsync();

            // Считаем записи каждого врача
            var doctorIds = doctors.Select(d => d.Id).ToList();
            var apptCounts = await _context.Appointments
                .Where(a => doctorIds.Contains(a.DoctorId))
                .GroupBy(a => a.DoctorId)
                .ToDictionaryAsync(g => g.Key, g => g.Count());

            var pendingCounts = await _context.Appointments
                .Where(a => doctorIds.Contains(a.DoctorId) && a.Status == AppointmentStatus.Pending)
                .GroupBy(a => a.DoctorId)
                .ToDictionaryAsync(g => g.Key, g => g.Count());

            ViewBag.ApptCounts = apptCounts;
            ViewBag.PendingCounts = pendingCounts;
            ViewBag.TotalDoctors = doctors.Count;

            return View(doctors);
        }

        // ===== УДАЛИТЬ ПАЦИЕНТА =====
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePatient(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user != null)
            {
                // Удаляем связи
                var roles = await _userManager.GetRolesAsync(user);
                await _userManager.RemoveFromRolesAsync(user, roles);
                await _userManager.DeleteAsync(user);
                TempData["SuccessMessage"] = $"Пациент {user.FullName} удалён";
            }
            return RedirectToAction("Patients");
        }

        // ===== УДАЛИТЬ ВРАЧА =====
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteDoctor(int id)
        {
            var doc = await _context.Doctors.FindAsync(id);
            if (doc != null)
            {
                _context.Doctors.Remove(doc);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Врач {doc.FullName} удалён";
            }
            return RedirectToAction("Doctors");
        }

        // ===== ПЕРЕКЛЮЧИТЬ АКТИВНОСТЬ ВРАЧА =====
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleDoctor(int id)
        {
            var doc = await _context.Doctors.FindAsync(id);
            if (doc != null)
            {
                doc.IsActive = !doc.IsActive;
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Врач {doc.FullName} {(doc.IsActive ? "активирован" : "деактивирован")}";
            }
            return RedirectToAction("Doctors");
        }
    }
}