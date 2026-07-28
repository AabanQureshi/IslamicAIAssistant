using Microsoft.EntityFrameworkCore;
using IslamCopilot.Common.Enums;
using IslamCopilot.Server.Data;
using IslamCopilot.ServiceContracts.Features.Chat;

namespace IslamCopilot.Server.DataServices.Features.Chat
{
    internal class ChatServerDataService : IChatService
    {
        private readonly AppDbContext context;

        public ChatServerDataService(AppDbContext context)
        {
            this.context = context;
        }

        public async Task<string> CreateSessionAsync(string userId)
        {
            var session = new ChatSession
            {
                UserId = userId,
                Title = "New Conversation",
                CreatedBy = userId
            };

            context.ChatSessions.Add(session);
            await context.SaveChangesAsync();
            return session.Id;
        }

        public async Task<List<ChatSession>> GetSessionsAsync(string userId)
        {
            return await context.ChatSessions
                .Where(s => s.UserId == userId && !s.IsDeleted)
                .OrderByDescending(s => s.UpdatedAt ?? s.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<ChatMessage>> GetMessagesAsync(string sessionId)
        {
            return await context.ChatMessages
                .Where(m => m.ChatSessionId == sessionId)
                .OrderBy(m => m.CreatedAt)
                .ToListAsync();
        }

        public async Task<string> SaveMessageAsync(string sessionId, MessageRole role, string content, int tokens, string? citations)
        {
            var message = new ChatMessage
            {
                ChatSessionId = sessionId,
                Role = role,
                Content = content,
                TokensUsed = tokens,
                Citations = citations,
                CreatedBy = role == MessageRole.User ? sessionId : "assistant"
            };

            context.ChatMessages.Add(message);

            // Update the session's UpdatedAt timestamp
            var session = await context.ChatSessions.FirstOrDefaultAsync(s => s.Id == sessionId);
            if (session != null)
            {
                session.UpdatedAt = DateTime.UtcNow;
            }

            await context.SaveChangesAsync();
            return message.Id;
        }
    }
}
