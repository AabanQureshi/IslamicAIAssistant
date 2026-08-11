using System.Text.Json;
using Ganss.Xss;
using IslamCopilot.Common.Enums;
using IslamCopilot.Server.Data.EF;
using IslamCopilot.ServiceContracts.Features.Cms;
using Microsoft.EntityFrameworkCore;

namespace IslamCopilot.Server.DataServices.Features.Cms;

/// <summary>
/// CMS page (landing / terms / privacy / app) read + write, including per-language
/// localizations. Rich-text BodyHtml is sanitized with an allowlist on every save
/// because it renders publicly though a Raw HTML pass — never trust editor HTML.
/// </summary>
public class CmsServerDataService : ICmsDataService
{
    private readonly IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> _factory;

    // Shared sanitizer — a single allowlisted instance is safe and cheap (it's stateless
    // after construction). Default allowlist covers p/b/i/em/strong/ul/ol/li/a[href]/img/
    // h1-6/blockquote/pre/code and strips style + script + javascript: urls.
    private static readonly HtmlSanitizer Sanitizer = CreateSanitizer();

    public CmsServerDataService(IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> factory)
    {
        _factory = factory;
    }

    private static HtmlSanitizer CreateSanitizer()
    {
        var s = new HtmlSanitizer();
        // Keep the strong default blocklist but explicitly forbid script/iframe/object/embed
        // so a pasted snippet can never smuggle an active payload through.
        s.AllowedTags.Remove("script");
        s.AllowedTags.Remove("iframe");
        s.AllowedTags.Remove("object");
        s.AllowedTags.Remove("embed");
        // External images are fine for marketing content; drop any style/inline-event attack surface.
        s.AllowedSchemes.Remove("javascript");
        return s;
    }

    public async Task<SitePageModel?> GetEditorPageAsync(string key, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var page = await db.SitePages.FirstOrDefaultAsync(p => p.Key == key && !p.IsDeleted, ct);
        if (page is null)
            return null;

        return await ToEditorModelAsync(db, page, ct);
    }

    public async Task<SitePageModel> SavePageAsync(PageInput input, string operatorId, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var page = await db.SitePages.FirstOrDefaultAsync(p => p.Key == input.Key && !p.IsDeleted, ct);
        if (page is null)
        {
            page = new SitePage
            {
                Id = Guid.NewGuid().ToString(),
                Key = input.Key,
                CreatedBy = operatorId
            };
            db.SitePages.Add(page);
        }

        page.Title = input.Title;
        page.Route = input.Route;
        page.Status = Enum.TryParse<SitePageStatus>(input.Status, ignoreCase: true, out var status)
            ? status
            : SitePageStatus.Draft;
        page.Audience = SiteAudience.Public;
        page.UpdatedAt = DateTime.UtcNow;
        page.UpdatedBy = operatorId;

        var sections = await db.PageSections
            .Where(s => s.SitePageId == page.Id && !s.IsDeleted)
            .ToListAsync(ct);
        var sectionsById = sections.ToDictionary(s => s.Id);

        var order = 0;
        foreach (var secInput in input.Sections)
        {
            if (secInput.Deleted)
            {
                if (secInput.Id is { Length: > 0 } sid && sectionsById.TryGetValue(sid, out var delSec))
                {
                    delSec.IsDeleted = true;
                    delSec.IsVisible = false;
                    delSec.UpdatedAt = DateTime.UtcNow;
                    delSec.UpdatedBy = operatorId;
                }
                continue;
            }

            PageSection section;
            if (secInput.Id is { Length: > 0 } id && sectionsById.TryGetValue(id, out var existing))
            {
                section = existing;
            }
            else
            {
                section = new PageSection { Id = Guid.NewGuid().ToString(), CreatedBy = operatorId };
                db.PageSections.Add(section);
            }

            section.SitePageId = page.Id;
            section.SortOrder = order++;
            section.SectionType = Enum.TryParse<SectionType>(secInput.SectionType, ignoreCase: true, out var stype)
                ? stype
                : SectionType.RichText;
            section.Title = secInput.Title;
            section.IsVisible = secInput.IsVisible;
            section.Config = secInput.Config;
            section.UpdatedAt = DateTime.UtcNow;
            section.UpdatedBy = operatorId;

            // Full-replace localizations for this section: remove existing (soft-delete to
            // keep the audit chain) and re-add from inputs.
            var existingLocs = await db.PageSectionLocalizations
                .Where(l => l.PageSectionId == section.Id && !l.IsDeleted)
                .ToListAsync(ct);
            foreach (var loc in existingLocs)
            {
                loc.IsDeleted = true;
                loc.UpdatedAt = DateTime.UtcNow;
                loc.UpdatedBy = operatorId;
            }

            foreach (var locInput in secInput.Localizations)
            {
                db.PageSectionLocalizations.Add(new PageSectionLocalization
                {
                    Id = Guid.NewGuid().ToString(),
                    PageSectionId = section.Id,
                    Language = NormalizeLanguage(locInput.Language),
                    Title = locInput.Title,
                    Subtitle = locInput.Subtitle,
                    BodyHtml = Sanitize(locInput.BodyHtml),
                    ItemsJson = locInput.Items is { Count: > 0 }
                        ? JsonSerializer.Serialize(locInput.Items)
                        : null,
                    ButtonText = locInput.ButtonText,
                    ButtonUrl = locInput.ButtonUrl,
                    ImageUrl = locInput.ImageUrl,
                    CreatedBy = operatorId,
                    UpdatedBy = operatorId
                });
            }
        }

        await db.SaveChangesAsync(ct);
        return await ToEditorModelAsync(db, page, ct);
    }

    public async Task<PublicPageModel?> GetPublishedAsync(string key, string language, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var page = await db.SitePages
            .FirstOrDefaultAsync(p => p.Key == key && p.Status == SitePageStatus.Published && !p.IsDeleted, ct);
        if (page is null)
            return null;

        var requested = NormalizeLanguage(language);
        var sections = await db.PageSections
            .Where(s => s.SitePageId == page.Id && s.IsVisible && !s.IsDeleted)
            .OrderBy(s => s.SortOrder)
            .ToListAsync(ct);

        var sectionIds = sections.Select(s => s.Id).ToList();
        var localizations = await db.PageSectionLocalizations
            .Where(l => sectionIds.Contains(l.PageSectionId) && !l.IsDeleted)
            .ToListAsync(ct);

        var bySection = localizations
            .GroupBy(l => l.PageSectionId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var result = sections.Select(section =>
        {
            var loc = BestLocalization(bySection.GetValueOrDefault(section.Id) ?? [], requested);
            return new PublicSectionModel
            {
                SectionType = section.SectionType.ToString(),
                IsVisible = section.IsVisible,
                Config = section.Config,
                Title = loc?.Title ?? string.Empty,
                Subtitle = loc?.Subtitle,
                BodyHtml = loc?.BodyHtml,
                Items = loc?.ItemsJson is { Length: > 0 } json ? DeserializeItems(json) : null,
                ButtonText = loc?.ButtonText,
                ButtonUrl = loc?.ButtonUrl,
                ImageUrl = loc?.ImageUrl
            };
        }).ToList();

        return new PublicPageModel
        {
            Key = page.Key,
            Language = requested,
            Title = page.Title,
            Route = page.Route,
            Sections = result
        };
    }

    // ── Helpers ─────────────────────────────────────────────

    private static async Task<SitePageModel> ToEditorModelAsync(
        IslamCopilot.Server.Data.Data.IslamCopilotDbContext db,
        SitePage page,
        CancellationToken ct)
    {
        var sections = await db.PageSections
            .Where(s => s.SitePageId == page.Id && !s.IsDeleted)
            .OrderBy(s => s.SortOrder)
            .ToListAsync(ct);
        var sectionIds = sections.Select(s => s.Id).ToList();
        var localizations = await db.PageSectionLocalizations
            .Where(l => sectionIds.Contains(l.PageSectionId) && !l.IsDeleted)
            .ToListAsync(ct);
        var bySection = localizations.GroupBy(l => l.PageSectionId).ToDictionary(g => g.Key, g => g.ToList());

        var sectionModels = sections.Select(section => new PageSectionModel
        {
            Id = section.Id,
            SectionType = section.SectionType.ToString(),
            SortOrder = section.SortOrder,
            IsVisible = section.IsVisible,
            Config = section.Config,
            Localizations = (bySection.GetValueOrDefault(section.Id) ?? [])
                .OrderBy(l => l.Language)
                .Select(l => new SectionLocalizationModel
                {
                    Language = l.Language,
                    Title = l.Title,
                    Subtitle = l.Subtitle,
                    BodyHtml = l.BodyHtml,
                    Items = l.ItemsJson is { Length: > 0 } json ? DeserializeItems(json) : null,
                    ButtonText = l.ButtonText,
                    ButtonUrl = l.ButtonUrl,
                    ImageUrl = l.ImageUrl
                })
                .ToList()
        }).ToList();

        return new SitePageModel
        {
            Id = page.Id,
            Key = page.Key,
            Title = page.Title,
            Route = page.Route,
            Status = page.Status.ToString(),
            Sections = sectionModels
        };
    }

    /// <summary>Exact-language match, else English, else first available.</summary>
    private static PageSectionLocalization? BestLocalization(List<PageSectionLocalization> locs, string language)
    {
        if (locs.Count == 0)
            return null;
        return locs.FirstOrDefault(l => l.Language == language)
            ?? locs.FirstOrDefault(l => l.Language == ContentLanguages.English)
            ?? locs[0];
    }

    private static string NormalizeLanguage(string language)
        => string.IsNullOrWhiteSpace(language) || ContentLanguages.All.Contains(language)
            ? (!string.IsNullOrWhiteSpace(language) ? language : ContentLanguages.English)
            : ContentLanguages.English;

    private static List<ContentItem>? DeserializeItems(string json)
    {
        try { return JsonSerializer.Deserialize<List<ContentItem>>(json); }
        catch { return null; }
    }

    private static string? Sanitize(string? html)
        => string.IsNullOrWhiteSpace(html) ? null : Sanitizer.Sanitize(html);
}