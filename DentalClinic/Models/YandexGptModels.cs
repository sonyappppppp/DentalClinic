using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace DentalClinic.Models
{
    // ===== Модели для API Яндекса =====

    public class YandexGptRequest
    {
        [JsonPropertyName("modelUri")]
        public string ModelUri { get; set; } = string.Empty;

        [JsonPropertyName("completionOptions")]
        public CompletionOptions CompletionOptions { get; set; } = new();

        [JsonPropertyName("messages")]
        public List<YandexMessage> Messages { get; set; } = new();
    }

    public class CompletionOptions
    {
        [JsonPropertyName("stream")]
        public bool Stream { get; set; } = false;

        [JsonPropertyName("temperature")]
        public double Temperature { get; set; } = 0.6;

        [JsonPropertyName("maxTokens")]
        public int MaxTokens { get; set; } = 1500;
    }

    public class YandexMessage
    {
        [JsonPropertyName("role")]
        public string Role { get; set; } = string.Empty;

        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;
    }

    public class YandexGptResponse
    {
        [JsonPropertyName("result")]
        public YandexResult? Result { get; set; }
    }

    public class YandexResult
    {
        [JsonPropertyName("alternatives")]
        public List<YandexAlternative>? Alternatives { get; set; }
    }

    public class YandexAlternative
    {
        [JsonPropertyName("message")]
        public YandexMessage? Message { get; set; }

        [JsonPropertyName("status")]
        public string? Status { get; set; }
    }

    // ===== Модель сообщения чата (для БД) =====

   

    // ===== DTO запроса с фронтенда =====

    public class ChatMessageRequest
    {
        public string Message { get; set; } = string.Empty;
    }
}