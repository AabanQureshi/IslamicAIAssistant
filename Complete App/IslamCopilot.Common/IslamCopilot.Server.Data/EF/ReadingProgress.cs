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

    /// <summary>Position within the reader, e.g. scroll offset or verse index.</summary>
    public int? Position { get; set; }

    public bool IsCompleted { get; set; }

    /// <summary>UTC timestamp of the last completion, used to derive the streak.</summary>
    public DateTime? LastCompletedAt { get; set; }

    /// <summary>Consecutive-day reading streak for this target.</summary>
    public int StreakDays { get; set; }
}
