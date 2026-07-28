using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using IslamCopilot.Common.Enums;

namespace IslamCopilot.Server.Data
{
    /// <summary>
    /// Represents a single message within a chat session.
    /// </summary>
    public class ChatMessage
    {
        [Key, MaxLength(100)]
        public string Id { get; private set; } = null!;

        [Required]
        public string ChatSessionId { get; set; } = null!;

        public ChatSession? ChatSession { get; set; }

        public MessageRole Role { get; set; }

        [Column(TypeName = "nvarchar(max)")]
        public string Content { get; set; } = null!;

        public string? Citations { get; set; }

        public int TokensUsed { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public string CreatedBy { get; set; } = null!;

        public ChatMessage()
        {
            Id = Guid.NewGuid().ToString();
        }
    }
}
