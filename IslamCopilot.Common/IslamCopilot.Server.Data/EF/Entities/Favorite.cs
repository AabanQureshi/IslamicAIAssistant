using System.ComponentModel.DataAnnotations;
using IslamCopilot.Common.Enums;

namespace IslamCopilot.Server.Data
{
    /// <summary>
    /// Represents a user favorite for Quran verses or hadith.
    /// </summary>
    public class Favorite
    {
        [Key, MaxLength(100)]
        public string Id { get; private set; } = null!;

        [Required]
        public string UserId { get; set; } = null!;

        public FavoriteTargetType TargetType { get; set; }

        public int? SurahId { get; set; }

        public int? AyahNumber { get; set; }

        public long? HadithId { get; set; }

        [StringLength(450)]
        public string Title { get; set; } = null!;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public string CreatedBy { get; set; } = null!;

        public Favorite()
        {
            Id = Guid.NewGuid().ToString();
        }
    }
}
