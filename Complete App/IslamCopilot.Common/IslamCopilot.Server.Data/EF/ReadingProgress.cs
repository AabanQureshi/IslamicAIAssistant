using System.ComponentModel.DataAnnotations;

namespace IslamCopilot.Server.Data.EF;

public class ReadingProgress : AuditEntityBase
{
    [Key]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [MaxLength(450)]
    public string UserId { get; set; } = string.Empty;

    public int? SurahNumber { get; set; }

    public int? AyahNumber { get; set; }

    public int? JuzNumber { get; set; }

    /// <summary>Hadith collection id when this row tracks a hadith book, else null (Quran row).</summary>
    public int? HadithBookId { get; set; }

    /// <summary>Chapter within the hadith book — needed to deep-link a resume.</summary>
    public int? HadithChapterId { get; set; }

    /// <summary>Hadith number within the book (string — e.g. "12a").</summary>
    [MaxLength(64)]
    public string? HadithNumber { get; set; }

    /// <summary>Position within the reader, e.g. scroll offset or verse index.</summary>
    public int? Position { get; set; }

    public bool IsCompleted { get; set; }

    /// <summary>UTC timestamp of the last completion, used to derive the streak.</summary>
    public DateTime? LastCompletedAt { get; set; }

    /// <summary>Consecutive-day reading streak for this target.</summary>
    public int StreakDays { get; set; }
}
