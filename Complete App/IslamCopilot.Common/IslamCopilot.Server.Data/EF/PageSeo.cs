using System.ComponentModel.DataAnnotations;
using IslamCopilot.Common.Enums;

namespace IslamCopilot.Server.Data.EF;

/// <summary>
/// Per-(page, language) search-engine metadata edited via the admin SEO module.
/// Rendered to the public <code>&lt;head&gt;</code> by the PageHead component.
/// </summary>
public class PageSeo : AuditEntityBase
{
    [Key]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [MaxLength(50)]
    public string PageKey { get; set; } = string.Empty;

    [MaxLength(10)]
    public string Language { get; set; } = ContentLanguages.English;

    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? MetaDescription { get; set; }

    [MaxLength(500)]
    public string? Canonical { get; set; }

    [MaxLength(50)]
    public string? Robots { get; set; }

    [MaxLength(200)]
    public string? OgTitle { get; set; }

    [MaxLength(500)]
    public string? OgDescription { get; set; }

    [MaxLength(1000)]
    public string? OgImage { get; set; }

    /// <summary>Raw JSON-LD (v1: stored as provided, rendered verbatim to head).</summary>
    public string? JsonLd { get; set; }
}