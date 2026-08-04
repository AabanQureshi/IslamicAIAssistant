using System.ComponentModel.DataAnnotations;
using IslamCopilot.Common.Enums;

namespace IslamCopilot.Server.Data.EF;

public class Bookmark : AuditEntityBase
{
    [Key]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [MaxLength(450)]
    public string UserId { get; set; } = string.Empty;

    public ContentType ContentType { get; set; }

    /// <summary>Source key: surah:ayah, hadith book·number, or conversation id.</summary>
    [MaxLength(100)]
    public string SourceId { get; set; } = string.Empty;

    /// <summary>Human-readable reference label for display, e.g. "Surah Al-Baqarah 2:255".</summary>
    [MaxLength(200)]
    public string? Reference { get; set; }
}
