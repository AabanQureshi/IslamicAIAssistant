using System.ComponentModel.DataAnnotations;

namespace IslamCopilot.Server.Data
{
    /// <summary>
    /// Represents a chat session between a user and the AI assistant.
    /// </summary>
    public class ChatSession
    {
        [Key, MaxLength(100)]
        public string Id { get; private set; } = null!;

        [Required]
        public string UserId { get; set; } = null!;

        [StringLength(450)]
        public string Title { get; set; } = null!;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public string CreatedBy { get; set; } = null!;

        public string? UpdatedBy { get; set; }

        public bool IsDeleted { get; set; }

        public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();

        public ChatSession()
        {
            Id = Guid.NewGuid().ToString();
        }
    }
}
