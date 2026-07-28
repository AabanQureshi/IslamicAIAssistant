using IslamCopilot.Common.Enums;
using IslamCopilot.Server.Data;

namespace IslamCopilot.ServiceContracts.Features.Chat
{
    /// <summary>
    /// Service contract for managing AI chat sessions and messages.
    /// </summary>
    public interface IChatService
    {
        Task<string> CreateSessionAsync(string userId);
        Task<List<ChatSession>> GetSessionsAsync(string userId);
        Task<List<ChatMessage>> GetMessagesAsync(string sessionId);
        Task<string> SaveMessageAsync(string sessionId, MessageRole role, string content, int tokens, string? citations);
    }
}
