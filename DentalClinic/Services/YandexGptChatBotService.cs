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

        public YandexGptChatBotService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        public async Task<string> GetAiResponseAsync(string userMessage, string? chatHistory)
        {
            var folderId = _configuration["YandexGpt:FolderId"];
            var apiKey = _configuration["YandexGpt:ApiKey"];
            var modelUri = _configuration["YandexGpt:ModelUri"];

            if (string.IsNullOrEmpty(apiKey) || string.IsNullOrEmpty(modelUri))
            {
                return "⚙️ Ошибка конфигурации: проверьте настройки YandexGpt.";
            }

            var messages = new List<YandexMessage>
            {
                new YandexMessage
                {
                    Role = "system",
                    Text = "Ты полезный ассистент стоматологической клиники DentalClinic. Отвечай вежливо, кратко и по делу. Не ставь диагнозы, а рекомендуй записаться к врачу. Отвечай на русском языке."
                }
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
