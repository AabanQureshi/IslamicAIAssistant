namespace IslamCopilot.Core.Models.Entities;

public class ChatMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ConversationId { get; set; }
    public string UserId { get; set; } = null!;
    public string Role { get; set; } = null!; // "user" or "assistant"
    public string Content { get; set; } = null!;
    public string? Sources { get; set; } // JSON: [{sourceType, sourceId, relevance}]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int TokenCount { get; set; }

    public Conversation Conversation { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
}