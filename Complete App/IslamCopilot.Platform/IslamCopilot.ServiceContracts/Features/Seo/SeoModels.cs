namespace IslamCopilot.ServiceContracts.Features.Seo;

public class PageSeoModel
{
    public string Id { get; set; } = string.Empty;
    public string PageKey { get; set; } = string.Empty;
    public string Language { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? MetaDescription { get; set; }
    public string? Canonical { get; set; }
    public string? Robots { get; set; }
    public string? OgTitle { get; set; }
    public string? OgDescription { get; set; }
    public string? OgImage { get; set; }
    public string? JsonLd { get; set; }
}

public class PageSeoInput
{
    public string PageKey { get; set; } = string.Empty;
    public string Language { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? MetaDescription { get; set; }
    public string? Canonical { get; set; }
    public string? Robots { get; set; }
    public string? OgTitle { get; set; }
    public string? OgDescription { get; set; }
    public string? OgImage { get; set; }
    public string? JsonLd { get; set; }
}

/// <summary>
/// The set of public pages that carry per-language SEO metadata. Editing is restricted
/// to these keys; the public head resolver maps a route back to one of them.
/// </summary>
public static class SeoPageCatalog
{
    /// <summary>(pageKey, route, label)</summary>
    public static readonly (string Key, string Route, string Label)[] Pages =
    [
        ("landing", "/", "Landing"),
        ("terms", "/terms", "Terms of Service"),
        ("privacy", "/privacy", "Privacy Policy")
    ];

    public static string RouteFor(string key)
        => (Pages.FirstOrDefault(p => p.Key == key).Route) ?? "/";
}