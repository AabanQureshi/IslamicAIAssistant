namespace IslamCopilot.ServiceContracts.Features.Seo;

public interface ISeoDataService
{
    /// <summary>All saved SEO rows across pages + languages.</summary>
    Task<IReadOnlyList<PageSeoModel>> ListSeoAsync(CancellationToken ct);

    /// <summary>Exact (page, language) row; null when none saved yet.</summary>
    Task<PageSeoModel?> GetSeoAsync(string pageKey, string language, CancellationToken ct);

    /// <summary>Best available SEO for public rendering: exact language, else English, else null.</summary>
    Task<PageSeoModel?> GetEffectiveAsync(string pageKey, string language, CancellationToken ct);

    /// <summary>Upsert per (PageKey, Language).</summary>
    Task<PageSeoModel> SaveSeoAsync(PageSeoInput input, string operatorId, CancellationToken ct);
}