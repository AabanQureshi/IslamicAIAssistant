using System.ComponentModel.DataAnnotations;
using IslamCopilot.Common.Enums;

namespace IslamCopilot.Server.Data.EF;

/// <summary>
/// A CMS-managed page (landing / terms / privacy / app pages). Holds page identity and
/// publish state; content lives in ordered PageSections and per-language localizations.
/// </summary>
public class SitePage : AuditEntityBase
{
    [Key]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>Stable lookup key ("landing" | "terms" | "privacy"). Unique.</summary>
    [MaxLength(50)]
    public string Key { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Route { get; set; } = string.Empty;

    public SiteAudience Audience { get; set; } = SiteAudience.Public;

    public SitePageStatus Status { get; set; } = SitePageStatus.Draft;
}