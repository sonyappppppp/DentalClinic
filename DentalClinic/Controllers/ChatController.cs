using DentalClinic.Data;
using DentalClinic.Models;
using DentalClinic.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace DentalClinic.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChatController : ControllerBase
    {
        private readonly IChatBotService _chatBotService;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        // ОДИН конструктор со всеми зависимостями
        public ChatController(
            IChatBotService chatBotService,
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _chatBotService = chatBotService;
            _context = context;
            _userManager = userManager;
        }

        // POST: /api/chat/message
        [Authorize]
        [HttpPost("message")]
        public async Task<IActionResult> SendMessage([FromBody] ChatMessageRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Message))
                return BadRequest("Сообщение пустое");

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
                return Unauthorized(new { error = "Не авторизован" });

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            var userInfo = new UserInfo
            {
                FullName = user.FullName,
                Phone = user.PhoneNumber,
                IsAuthenticated = true
            };

            var history = await _context.ChatMessages
                .Where(m => m.UserId == userId)
                .OrderByDescending(m => m.Timestamp)
                .Take(6).ToListAsync();
            var historyText = string.Join("\n", history.Select(m => $"{m.Sender}: {m.Text}").Reverse());

            var aiText = await _chatBotService.GetAiResponseAsync(request.Message, historyText, userInfo);

            _context.ChatMessages.AddRange(
                new ChatMessage { UserId = userId, Sender = "User", Text = request.Message, Timestamp = DateTime.UtcNow },
                new ChatMessage { UserId = userId, Sender = "AI", Text = aiText, Timestamp = DateTime.UtcNow });
            await _context.SaveChangesAsync();

            return Ok(new { userMessage = request.Message, aiMessage = new { text = aiText } });
        }

        // POST: /api/chat/book — запись из данных профиля
        [Authorize]
        [HttpPost("book")]
        public async Task<IActionResult> BookAppointment([FromBody] BookRequest request)
        {
            Console.WriteLine($"=== BOOK: Date={request.Date}, Time={request.Time}, Service={request.Service} ===");

            if (string.IsNullOrEmpty(request.Date) || string.IsNullOrEmpty(request.Time))
                return BadRequest(new { error = "Не все данные заполнены" });

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
                return Unauthorized(new { error = "Не авторизован" });

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            if (!DateTime.TryParse(request.Date, out var date))
                return BadRequest(new { error = "Неверная дата" });
            if (!TimeSpan.TryParse(request.Time, out var time))
                return BadRequest(new { error = "Неверное время" });

            var doctor = await _context.Doctors
                .Where(d => d.IsActive &&
                       (string.IsNullOrEmpty(request.Service) || d.Services.Contains(request.Service)))
                .FirstOrDefaultAsync();
            if (doctor == null)
                doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.IsActive);
            if (doctor == null)
                return BadRequest(new { error = "Нет доступных врачей" });

            var appointment = new Appointment
            {
                DoctorId = doctor.Id,
                PatientId = userId,
                AppointmentDate = date,
                AppointmentTime = time,
                Service = request.Service ?? "Консультация",
                Description = $"Запись через чат-бот. Пациент: {user.FullName}, Тел: {user.PhoneNumber}",
                Status = AppointmentStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();
            Console.WriteLine($"=== BOOK ✅ Id={appointment.Id} ===");

            return Ok(new
            {
                success = true,
                message = $"Вы записаны на {date:dd.MM.yyyy} в {time:hh\\:mm} к {doctor.FullName} ({doctor.Specialty})",
                appointmentId = appointment.Id
            });
        }
    }

    // ✅ BookRequest ВНУТРИ namespace
    public class BookRequest
    {
        public string Date { get; set; } = string.Empty;
        public string Time { get; set; } = string.Empty;
        public string? Service { get; set; }
    }
}