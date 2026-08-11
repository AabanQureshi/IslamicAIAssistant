using System.ComponentModel.DataAnnotations;
using IslamCopilot.Common.Enums;

namespace IslamCopilot.Server.Data.EF;

/// <summary>
/// Per-language content for a PageSection (row-per-language, unique (section, language)).
/// BodyHtml is the rich-text field, sanitized on save; ItemsJson holds structured lists
/// (feature cards / steps / stats). Plain text fields render Razor-escaped.
/// </summary>
public class PageSectionLocalization : AuditEntityBase
{
    [Key]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [MaxLength(50)]
    public string PageSectionId { get; set; } = string.Empty;

    [MaxLength(10)]
    public string Language { get; set; } = ContentLanguages.English;

    [MaxLength(500)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Subtitle { get; set; }

    /// <summary>Rich-text HTML, sanitized with an allowlist before persisting.</summary>
    public string? BodyHtml { get; set; }

    /// <summary>JSON structured list: [{ title, subtitle, text, icon, url }] for grids/steps/stats.</summary>
    public string? ItemsJson { get; set; }

    [MaxLength(200)]
    public string? ButtonText { get; set; }

    [MaxLength(500)]
    public string? ButtonUrl { get; set; }

    [MaxLength(1000)]
    public string? ImageUrl { get; set; }
}