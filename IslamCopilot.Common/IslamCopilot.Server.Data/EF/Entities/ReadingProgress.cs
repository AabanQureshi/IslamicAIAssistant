using System.ComponentModel.DataAnnotations;

namespace IslamCopilot.Server.Data
{
    /// <summary>
    /// Represents a user's reading progress for Quran or hadith content.
    /// </summary>
    public class ReadingProgress
    {
        [Key, MaxLength(100)]
        public string Id { get; private set; } = null!;

        [Required]
        public string UserId { get; set; } = null!;

        public int? SurahId { get; set; }

        public int? AyahNumber { get; set; }

        public long? HadithId { get; set; }

        [StringLength(450)]
        public string? LastPosition { get; set; }

        public decimal PercentComplete { get; set; }

        public DateTime LastReadAt { get; set; } = DateTime.UtcNow;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public string CreatedBy { get; set; } = null!;

        public string? UpdatedBy { get; set; }

        public bool IsDeleted { get; set; }

        public ReadingProgress()
        {
            Id = Guid.NewGuid().ToString();
        }
    }
}
