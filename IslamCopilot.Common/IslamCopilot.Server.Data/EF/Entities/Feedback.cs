using System.ComponentModel.DataAnnotations;
using IslamCopilot.Common.Enums;

namespace IslamCopilot.Server.Data
{
    /// <summary>
    /// Represents user feedback (thumbs up/down) for AI responses or the application.
    /// </summary>
    public class Feedback
    {
        [Key, MaxLength(100)]
        public string Id { get; private set; } = null!;

        public string? UserId { get; set; }

        public FeedbackTargetType TargetType { get; set; }

        [StringLength(100)]
        public string TargetId { get; set; } = null!;

        public int Rating { get; set; }

        [StringLength(4000)]
        public string? Comment { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public string CreatedBy { get; set; } = null!;

        public Feedback()
        {
            Id = Guid.NewGuid().ToString();
        }
    }
}
