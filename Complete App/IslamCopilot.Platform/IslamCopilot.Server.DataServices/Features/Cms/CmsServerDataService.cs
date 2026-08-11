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
        {
            // First open of a known public page -> seed editable defaults (still Draft) so the
            // CMS isn't a blank slate and admins edit real, familiar copy. Publishing switches
            // the public page to data-driven rendering.
            var seed = DefaultsFor(key);
            if (seed is null)
                return null;
            return await SavePageAsync(seed, System.Guid.Empty.ToString(), ct);
        }

        return await ToEditorModelAsync(db, page, ct);
    }

    /// <summary>Seed scaffolding (Draft) for the public pages — mirrors the current hardcoded landing copy.</summary>
    private static PageInput? DefaultsFor(string key)
    {
        var en = ContentLanguages.English;
        SectionInput S(string type, string title, params (string lang, string t, string? sub, List<ContentItem>? items, string? body, string? btn, string? url)[] locs)
            => new()
            {
                SectionType = type,
                Title = title,
                Localizations = locs
                    .Select(l => new SectionLocalizationInput
                    {
                        Language = l.lang,
                        Title = l.t,
                        Subtitle = l.sub,
                        Items = l.items,
                        BodyHtml = l.body,
                        ButtonText = l.btn,
                        ButtonUrl = l.url
                    })
                    .ToList()
            };

        switch (key)
        {
            case "landing":
                return new PageInput
                {
                    Key = key,
                    Title = "IslamCopilot",
                    Route = "/",
                    Status = "Draft",
                    Sections =
                    [
                        S("Hero", "Hero",
                            (en, "Your Gateway to Islamic Knowledge", "Quran. Hadith. AI-Powered Answers. Your complete Islamic learning companion with scholarly citations, semantic search, and multi-language support.", null,
                             null, "Start Free", "/Account/Register")),
                        S("FeatureGrid", "All 16 Features at Your Fingertips",
                            (en, "All 16 Features at Your Fingertips", "Access the Quran, authentic Hadith collections, scholarly tafsir, AI-powered answers, bookmarks, progress tracking, achievements, and more.",
                             [
                                 new("Quran Reader", null, "Browse all 114 Surahs with Arabic text, translations, transliteration, and multiple tafsir.", "book", null),
                                 new("Hadith Library", null, "Complete access to all 6 authentic collections with sanad, matn, and grade.", "layers", null),
                                 new("AI Chat", null, "Ask any Islamic question and get streaming scholarly answers with real citations.", "chat", null),
                                 new("Semantic Search", null, "Find meaning, not just keywords, across Quran, Hadith, and scholarly works.", "search", null),
                                 new("Bookmarks & Progress", null, "Bookmark ayahs, Hadith, and conversations. Track reading progress with streaks.", "bookmark", null),
                                 new("Multi-Language", null, "Full support for English, Arabic, Urdu, and more.", "globe", null)
                             ], null, null, null)),
                        S("RichText", "Read & Explore the Holy Quran",
                            (en, "Read & Explore the Holy Quran", "Access all 114 Surahs with authentic Arabic text, multiple translations, and tafsir from renowned scholars.", null,
                             "<p>Read the Quran with authentic Arabic text, translations, and scholarly tafsir.</p>", "Explore Quran", "/app/quran")),
                        S("Steps", "Three Simple Steps",
                            (en, "Three Simple Steps", "Get cited, verified Islamic knowledge in seconds.",
                             [
                                 new("Ask Your Question", null, "Type any Islamic question naturally.", null, null),
                                 new("AI Retrieval", null, "Searches Quran, Hadith, and scholarly works semantically.", null, null),
                                 new("Get Answers", null, "Receive cited, verified responses with references.", null, null)
                             ], null, null, null)),
                        S("RichText", "Chat With Islamic Knowledge",
                            (en, "Chat With Islamic Knowledge", "Ask any question and get scholarly answers with real citations from Quran and authentic Hadith collections.", null,
                             "<p>Ask any question and get scholarly answers with real citations.</p>", "Start Chatting", "/app/chat")),
                        S("RichText", "Choose Your Plan",
                            (en, "Choose Your Plan", "Free and Premium plans to suit your learning journey.", null,
                             "<p>Start free with 10 AI questions a day, or go Premium for unlimited AI chat and all tafsir works.</p>", "See Pricing", "/app/account/subscription"))
                    ]
                };
            case "terms":
                return new PageInput
                {
                    Key = key,
                    Title = "Terms of Service",
                    Route = "/terms",
                    Status = "Draft",
                    Sections =
                    [
                        S("RichText", "1. Acceptance of Terms",
                            (en, "1. Acceptance of Terms", null, null,
                             "<p>By accessing or using IslamCopilot, you agree to be bound by these Terms of Service and our Privacy Policy. If you do not agree, please do not use the service.</p>", null, null)),
                        S("RichText", "2. AI Answers",
                            (en, "2. AI Answers", null, null,
                             "<p>Answers generated by our AI are provided for general information and educational purposes only. They are not a substitute for qualified religious or scholarly advice. Always refer to the cited Quranic verses and hadith for verification.</p>", null, null)),
                        S("RichText", "3. Use of the Service",
                            (en, "3. Use of the Service", null, null,
                             "<p>You agree to use IslamCopilot lawfully, not to misuse the service, and not to attempt to access areas you are not authorized to use.</p>", null, null))
                    ]
                };
            case "privacy":
                return new PageInput
                {
                    Key = key,
                    Title = "Privacy Policy",
                    Route = "/privacy",
                    Status = "Draft",
                    Sections =
                    [
                        S("RichText", "1. Information We Collect",
                            (en, "1. Information We Collect", null, null,
                             "<p>We collect account information, reading preferences, bookmarks, and interaction data needed to operate the service. Chat messages are private to you and are not publicly shared.</p>", null, null)),
                        S("RichText", "2. How We Use Data",
                            (en, "2. How We Use Data", null, null,
                             "<p>We use aggregated and de-identified interaction data to operate, improve, and secure IslamCopilot, and to train and improve our AI models. Your personal chat content is not disclosed to third parties in identifiable form.</p>", null, null)),
                        S("RichText", "3. Data Retention",
                            (en, "3. Data Retention", null, null,
                             "<p>We retain data for as long as needed to provide the service and comply with legal obligations. You may request access to or deletion of your account data.</p>", null, null))
                    ]
                };
            default:
                return null;
        }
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