namespace DentalClinic.Services
{
    public interface IChatBotService
    {
        Task<string> GetAiResponseAsync(string userMessage, string? chatHistory, UserInfo? userInfo = null);
    }

    public class UserInfo
    {
        public string? FullName { get; set; }
        public string? Phone { get; set; }
        public bool IsAuthenticated { get; set; }
    }
}
