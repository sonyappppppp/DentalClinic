namespace DentalClinic.Services
{
  
        public interface IChatBotService
        {
            Task<string> GetAiResponseAsync(string userMessage, string? chatHistory);
        }
    
}
