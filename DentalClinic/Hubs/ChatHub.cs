using DentalClinic.Data;
using DentalClinic.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using DentalClinic.Data; // Замените на ваш namespace с DbContext
using DentalClinic.Services;

namespace DentalClinic.Hubs
{
    [Authorize] // Требует авторизации пользователя
    public class ChatHub : Hub
    {
        private readonly IChatBotService _chatBotService;
        private readonly ApplicationDbContext _context;

        public ChatHub(IChatBotService chatBotService, ApplicationDbContext context)
        {
            _chatBotService = chatBotService;
            _context = context;
        }

        public async Task SendMessageToBot(string userMessage)
        {
            if (string.IsNullOrWhiteSpace(userMessage))
                return;

            // Получаем ID авторизованного пользователя из контекста SignalR
            var userId = Context.UserIdentifier;
            if (string.IsNullOrEmpty(userId))
            {
                await Clients.Caller.SendAsync("OnError", "Вы не авторизованы.");
                return;
            }

            // 1. Сохраняем сообщение пользователя в БД
            var userMsg = new ChatMessage
            {
                UserId = userId,
                Sender = "User",
                Text = userMessage,
                Timestamp = DateTime.UtcNow
            };
            _context.ChatMessages.Add(userMsg);

            // 2. Получаем историю для контекста (последние 6 сообщений)
            var history = await _context.ChatMessages
                .Where(m => m.UserId == userId)
                .OrderByDescending(m => m.Timestamp)
                .Take(6)
                .ToListAsync();

            var historyText = string.Join("\n", history.Select(m => $"{m.Sender}: {m.Text}").Reverse());

            // Опционально: можно отправить клиенту сигнал "Бот печатает..."
            await Clients.Caller.SendAsync("BotTyping", true);

            try
            {
                // 3. Запрашиваем ответ у YandexGPT (через наш HTTP-сервис)
                var aiResponseText = await _chatBotService.GetAiResponseAsync(userMessage, historyText);

                // 4. Сохраняем ответ AI в БД
                var aiMsg = new ChatMessage
                {
                    UserId = userId,
                    Sender = "AI",
                    Text = aiResponseText,
                    Timestamp = DateTime.UtcNow
                };
                _context.ChatMessages.Add(aiMsg);
                await _context.SaveChangesAsync();

                // 5. Отправляем ответ обратно конкретному пользователю
                await Clients.Caller.SendAsync("ReceiveBotMessage", aiMsg);
            }
            catch (Exception ex)
            {
                await Clients.Caller.SendAsync("OnError", "Произошла ошибка при общении с ботом.");
                // Здесь желательно добавить логирование: _logger.LogError(ex, "Ошибка YandexGPT");
            }
            finally
            {
                // Убираем индикатор "Бот печатает..."
                await Clients.Caller.SendAsync("BotTyping", false);
            }
        }
    }
}