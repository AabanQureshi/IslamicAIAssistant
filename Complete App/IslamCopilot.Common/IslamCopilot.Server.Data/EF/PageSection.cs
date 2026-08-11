using System.ComponentModel.DataAnnotations;
using IslamCopilot.Common.Enums;

namespace IslamCopilot.Server.Data.EF;

/// <summary>
/// One ordered section on a CMS page. Content per language lives in
/// PageSectionLocalization rows keyed by section + language.
/// </summary>
public class PageSection : AuditEntityBase
{
    [Key]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [MaxLength(50)]
    public string SitePageId { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public SectionType SectionType { get; set; }

    /// <summary>Structural label shown in the editor, not rendered content.</summary>
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    public bool IsVisible { get; set; } = true;

    /// <summary>JSON per-type options (e.g. grid column count). Parsed defensively on use.</summary>
    [MaxLength(2000)]
    public string? Config { get; set; }
}