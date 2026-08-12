using IslamCopilot.Common.Enums;
using IslamCopilot.Server.Data.EF;
using IslamCopilot.ServiceContracts.Features.Seo;
using Microsoft.EntityFrameworkCore;

namespace IslamCopilot.Server.DataServices.Features.Seo;

/// <summary>
/// Per-(page, language) search-engine metadata. Rows are one-to-one with the PageSeo
/// table; an upsert keeps a single row per (PageKey, Language) via the unique index.
/// </summary>
public class SeoServerDataService : ISeoDataService
{
    private readonly IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> _factory;

    public SeoServerDataService(IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> factory)
    {
        _factory = factory;
    }

    private static string NormalizeLanguage(string language)
        => string.IsNullOrWhiteSpace(language) || ContentLanguages.All.Contains(language)
            ? (!string.IsNullOrWhiteSpace(language) ? language : ContentLanguages.English)
            : ContentLanguages.English;

    public async Task<IReadOnlyList<PageSeoModel>> ListSeoAsync(CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.PageSeos
            .OrderBy(s => s.PageKey).ThenBy(s => s.Language)
            .Select(s => ToModel(s))
            .ToListAsync(ct);
    }

    public async Task<PageSeoModel?> GetSeoAsync(string pageKey, string language, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var row = await db.PageSeos
            .FirstOrDefaultAsync(s => s.PageKey == pageKey && s.Language == NormalizeLanguage(language), ct);
        return row is null ? null : ToModel(row);
    }

    public async Task<PageSeoModel?> GetEffectiveAsync(string pageKey, string language, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var lang = NormalizeLanguage(language);
        var row = await db.PageSeos
            .Where(s => s.PageKey == pageKey)
            .OrderBy(s => s.Language == lang ? 0 : s.Language == ContentLanguages.English ? 1 : 2)
            .FirstOrDefaultAsync(ct);
        return row is null ? null : ToModel(row);
    }

    public async Task<PageSeoModel> SaveSeoAsync(PageSeoInput input, string operatorId, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var lang = NormalizeLanguage(input.Language);

        var row = await db.PageSeos
            .FirstOrDefaultAsync(s => s.PageKey == input.PageKey && s.Language == lang, ct);
        if (row is null)
        {
            row = new PageSeo { Id = Guid.NewGuid().ToString(), PageKey = input.PageKey, Language = lang, CreatedBy = operatorId };
            db.PageSeos.Add(row);
        }

        row.Title = input.Title;
        row.MetaDescription = input.MetaDescription;
        row.Canonical = input.Canonical;
        row.Robots = input.Robots;
        row.OgTitle = input.OgTitle;
        row.OgDescription = input.OgDescription;
        row.OgImage = input.OgImage;
        row.JsonLd = input.JsonLd;
        row.UpdatedAt = DateTime.UtcNow;
        row.UpdatedBy = operatorId;

        await db.SaveChangesAsync(ct);
        return ToModel(row);
    }

    private static PageSeoModel ToModel(PageSeo s) => new()
    {
        Id = s.Id,
        PageKey = s.PageKey,
        Language = s.Language,
        Title = s.Title,
        MetaDescription = s.MetaDescription,
        Canonical = s.Canonical,
        Robots = s.Robots,
        OgTitle = s.OgTitle,
        OgDescription = s.OgDescription,
        OgImage = s.OgImage,
        JsonLd = s.JsonLd
    };
}