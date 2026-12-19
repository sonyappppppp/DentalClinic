using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using DentalClinic.Models;

namespace DentalClinic.Services
{
    public class YandexGptChatBotService : IChatBotService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        private const string SystemPromptBase = @"Ты — виртуальный ассистент стоматологической клиники DentalClinic.
Отвечай вежливо, кратко и по делу на русском языке. Не ставь диагнозы, а рекомендуй записаться к врачу.

ПРАВИЛА ЗАПИСИ НА ПРИЁМ:
1. Когда пациент хочет записаться, уточни ДАТУ, ВРЕМЯ и УСЛУГУ.
2. ИМЯ И ТЕЛЕФОН СПРАШИВАТЬ НЕ НУЖНО — они уже известны из профиля пользователя.
3. Когда ВСЕ данные получены (дата, время, услуга) — в самом конце ответа добавь МАРКЕР:
   [BOOK:ДАТА|ВРЕМЯ|УСЛУГА]
4. Дату указывай в формате ГГГГ-ММ-ДД (например, 2026-12-20).
5. Время в формате ЧЧ:ММ (например, 13:00).
6. Если пациент не указал услугу — предложи ""Консультация"".
7. Если пациент не указал дату — предложи ближайший рабочий день.
8. После добавления маркера напиши короткое подтверждение для пациента.

ПРИМЕРЫ:
- Пациент: ""Хочу записаться"" → ты: ""Конечно! Подскажите желаемую дату, время приёма и услугу?""
- Пациент: ""Завтра в 13:00"" → ты: ""Отлично! Какую услугу вы хотите?""
- Пациент: ""Консультация"" → ты: ""Записываю вас на завтра в 13:00 на консультацию. Ждём вас! [BOOK:2026-12-20|13:00|Консультация]""

СПИСОК УСЛУГ: Консультация, Лечение кариеса, Чистка, Отбеливание, Удаление, Имплантация, 
Брекеты, Протезирование, Детский приём, Пародонтология, Ортодонтия.";

        public YandexGptChatBotService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        public async Task<string> GetAiResponseAsync(string userMessage, string? chatHistory, UserInfo? userInfo = null)
        {
            var folderId = _configuration["YandexGpt:FolderId"];
            var apiKey = _configuration["YandexGpt:ApiKey"];
            var modelUri = _configuration["YandexGpt:ModelUri"];

            if (string.IsNullOrEmpty(apiKey) || string.IsNullOrEmpty(modelUri))
            {
                return "⚙️ Ошибка конфигурации: проверьте настройки YandexGpt.";
            }

            // Формируем системный промпт с учётом данных пользователя
            string systemPrompt = SystemPromptBase;

            if (userInfo != null && userInfo.IsAuthenticated)
            {
                systemPrompt += $@"

ТЕКУЩИЙ ПОЛЬЗОВАТЕЛЬ АВТОРИЗОВАН. ЕГО ДАННЫЕ ИЗ ПРОФИЛЯ:
- Имя: {userInfo.FullName ?? "Не указано"}
- Телефон: {userInfo.Phone ?? "Не указан"}

НЕ СПРАШИВАЙ У НЕГО ИМЯ И ТЕЛЕФОН — ОНИ УЖЕ ЕСТЬ. Используй их автоматически при создании записи.";
            }
            else
            {
                systemPrompt += @"

ПОЛЬЗОВАТЕЛЬ НЕ АВТОРИЗОВАН. Если он хочет записаться, сначала попроси его войти в систему или зарегистрироваться.";
            }

            var messages = new List<YandexMessage>
            {
                new YandexMessage { Role = "system", Text = systemPrompt }
            };

            if (!string.IsNullOrEmpty(chatHistory))
            {
                messages.Add(new YandexMessage { Role = "user", Text = $"История диалога:\n{chatHistory}" });
            }

            messages.Add(new YandexMessage { Role = "user", Text = userMessage });

            var request = new YandexGptRequest
            {
                ModelUri = modelUri,
                CompletionOptions = new CompletionOptions { Stream = false, Temperature = 0.6, MaxTokens = 1500 },
                Messages = messages
            };

            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Api-Key", apiKey);

            try
            {
                var response = await _httpClient.PostAsJsonAsync(
                    "foundationModels/v1/completion",
                    request);

                response.EnsureSuccessStatusCode();

                var result = await response.Content.ReadFromJsonAsync<YandexGptResponse>();

                return result?.Result?.Alternatives?.FirstOrDefault()?.Message?.Text
                       ?? "Извините, я не смог сформировать ответ.";
            }
            catch (Exception ex)
            {
                return $"⚠️ Ошибка: {ex.Message}";
            }
        }
    }
}
