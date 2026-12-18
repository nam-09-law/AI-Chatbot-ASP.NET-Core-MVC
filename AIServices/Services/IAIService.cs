using AIServices.Models;

namespace AIServices.Services
{
    public interface IAIService
    {
        Task<string> GetResponseAsync(
            IReadOnlyList<ChatMessage> messages);
    }
}