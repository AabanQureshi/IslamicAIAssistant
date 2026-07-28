using System.ComponentModel.DataAnnotations;
using IslamCopilot.Common.Enums;

namespace IslamCopilot.Server.Data
{
    /// <summary>
    /// Represents a user bookmark for Quran verses, hadith, or AI conversations.
    /// </summary>
    public class Bookmark
    {
        [Key, MaxLength(100)]
        public string Id { get; private set; } = null!;

        [Required]
        public string UserId { get; set; } = null!;

        public BookmarkTargetType TargetType { get; set; }

        public int? SurahId { get; set; }

        public int? AyahNumber { get; set; }

        public long? HadithId { get; set; }

        public string? ChatSessionId { get; set; }

        [StringLength(450)]
        public string Title { get; set; } = null!;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public string CreatedBy { get; set; } = null!;

        public string? UpdatedBy { get; set; }

        public bool IsDeleted { get; set; }

        public Bookmark()
        {
            Id = Guid.NewGuid().ToString();
        }
    }
}
