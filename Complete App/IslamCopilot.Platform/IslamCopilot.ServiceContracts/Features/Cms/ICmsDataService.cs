namespace IslamCopilot.ServiceContracts.Features.Cms;

public interface ICmsDataService
{
    /// <summary>Full page incl. all sections + every language (editor source of truth). Null when the page key is unknown.</summary>
    Task<SitePageModel?> GetEditorPageAsync(string key, CancellationToken ct);

    /// <summary>Full-replace upsert of a page's sections/localizations. Sanitizes rich-text BodyHtml on save.</summary>
    Task<SitePageModel> SavePageAsync(PageInput input, string operatorId, CancellationToken ct);

    /// <summary>Published, language-best-matched page for public rendering; falls back to English. Null when not published.</summary>
    Task<PublicPageModel?> GetPublishedAsync(string key, string language, CancellationToken ct);
}