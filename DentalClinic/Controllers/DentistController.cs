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
        public DentistController(ApplicationDbContext context) => _context = context;

        public IActionResult Index() => View();

        public async Task<IActionResult> Appointments()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "";
            var myDoctorIds = await _context.Doctors
                .Where(d => d.AspNetUserId == userId).Select(d => d.Id).ToListAsync();

            IQueryable<Appointment> q = _context.Appointments.Include(a => a.Doctor);
            // Если связи нет (AspNetUserId не заполнен) — показываем все, чтобы не было пусто
            if (myDoctorIds.Count > 0)
                q = q.Where(a => myDoctorIds.Contains(a.DoctorId));

            var list = await q.OrderByDescending(a => a.AppointmentDate).ThenBy(a => a.AppointmentTime)
                              .ToListAsync();
            return View(list);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirm(int id)
        {
            var a = await _context.Appointments.FindAsync(id);
            if (a != null) { a.Status = AppointmentStatus.Confirmed; await _context.SaveChangesAsync(); }
            TempData["SuccessMessage"] = "Подтверждено";
            return RedirectToAction("Appointments");
        }

        public IActionResult Schedule() => View();
    }
}