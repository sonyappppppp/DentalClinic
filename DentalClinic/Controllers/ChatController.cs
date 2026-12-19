using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DentalClinic.Data;
using DentalClinic.Models;
using DentalClinic.Services;

namespace DentalClinic.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChatController : ControllerBase
    {
        private readonly IChatBotService _chatBotService;
        private readonly ApplicationDbContext _context;

        public ChatController(IChatBotService chatBotService, ApplicationDbContext context)
        {
            _chatBotService = chatBotService;
            _context = context;
        }

        [HttpPost("message")]
        public async Task<IActionResult> SendMessage([FromBody] ChatMessageRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Message))
                return BadRequest("Сообщение пустое");

            // Временно — гость. Позже замените на User.FindFirst(...)
            var userId = "guest";

            // История (последние 6 сообщений)
            var history = await _context.ChatMessages
                .Where(m => m.UserId == userId)
                .OrderByDescending(m => m.Timestamp)
                .Take(6)
                .ToListAsync();

            var historyText = string.Join("\n", history.Select(m => $"{m.Sender}: {m.Text}").Reverse());

            // Запрос к YandexGPT
            var aiText = await _chatBotService.GetAiResponseAsync(request.Message, historyText);

            // Сохраняем в БД
            //_context.ChatMessages.Add(new ChatMessage
            //{
            //    UserId = userId,
            //    Sender = "User",
            //    Text = request.Message,
            //    Timestamp = DateTime.UtcNow
            //});
            //_context.ChatMessages.Add(new ChatMessage
            //{
            //    UserId = userId,
            //    Sender = "AI",
            //    Text = aiText,
            //    Timestamp = DateTime.UtcNow
            //});
            //await _context.SaveChangesAsync();

            return Ok(new { userMessage = request.Message, aiMessage = new { text = aiText } });
        }
    }
}
