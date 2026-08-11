namespace IslamCopilot.ServiceContracts.Features.Cms;

/// <summary>One element of a structured list (feature cards, steps, stats).</summary>
public record ContentItem(string? Title, string? Subtitle, string? Text, string? Icon, string? Url);

// ── Write/editor inputs ──

public class SectionLocalizationInput
{
    public string Language { get; set; } = "en";
    public string Title { get; set; } = string.Empty;
    public string? Subtitle { get; set; }
    public string? BodyHtml { get; set; }
    public List<ContentItem>? Items { get; set; }
    public string? ButtonText { get; set; }
    public string? ButtonUrl { get; set; }
    public string? ImageUrl { get; set; }
}

public class SectionInput
{
    public string Id { get; set; } = string.Empty;
    public string SectionType { get; set; } = "RichText";
    public string Title { get; set; } = string.Empty;
    public bool IsVisible { get; set; } = true;
    public string? Config { get; set; }
    public bool Deleted { get; set; }
    public List<SectionLocalizationInput> Localizations { get; set; } = [];
}

public class PageInput
{
    public string Key { get; set; } = "landing";
    public string Title { get; set; } = string.Empty;
    public string Route { get; set; } = "/";
    public string Status { get; set; } = "Draft"; // Draft | Published
    public List<SectionInput> Sections { get; set; } = [];
}

// ── Editor read models ──

public class SectionLocalizationModel
{
    public string Language { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Subtitle { get; set; }
    public string? BodyHtml { get; set; }
    public List<ContentItem>? Items { get; set; }
    public string? ButtonText { get; set; }
    public string? ButtonUrl { get; set; }
    public string? ImageUrl { get; set; }
}

public class PageSectionModel
{
    public string Id { get; set; } = string.Empty;
    public string SectionType { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsVisible { get; set; } = true;
    public string? Config { get; set; }
    public List<SectionLocalizationModel> Localizations { get; set; } = [];
}

public class SitePageModel
{
    public string Id { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Route { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public List<PageSectionModel> Sections { get; set; } = [];
}

// ── Public render model (language resolved server-side, fallback to en) ──

public class PublicSectionModel
{
    public string SectionType { get; set; } = string.Empty;
    public bool IsVisible { get; set; } = true;
    public string? Config { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Subtitle { get; set; }
    public string? BodyHtml { get; set; }
    public List<ContentItem>? Items { get; set; }
    public string? ButtonText { get; set; }
    public string? ButtonUrl { get; set; }
    public string? ImageUrl { get; set; }
}

public class PublicPageModel
{
    public string Key { get; set; } = string.Empty;
    public string Language { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Route { get; set; } = string.Empty;
    public List<PublicSectionModel> Sections { get; set; } = [];
}