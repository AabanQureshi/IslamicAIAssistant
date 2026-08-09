using IslamCopilot.Server.Data.EF;
using IslamCopilot.ServiceContracts.Features.Knowledge;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;

namespace IslamCopilot.Server.DataServices.Features.Knowledge;

/// <summary>
/// Read-only access to the Quran/Hadith knowledge base. All queries project
/// straight to DTOs — no entity leakage. Static catalogs (surahs, books) are
/// cached in the distributed cache (Redis); verse/hadith content is always fresh.
/// </summary>
public class KnowledgeServerDataService : IKnowledgeDataService
{
    private static readonly JsonSerializerOptions CacheJson = new(JsonSerializerDefaults.Web);

    private readonly IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> _factory;
    private readonly IDistributedCache _cache;
    private const int MaxAyahs = 300;

    public KnowledgeServerDataService(
        IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> factory,
        IDistributedCache cache)
    {
        _factory = factory;
        _cache = cache;
    }

    public async Task<IReadOnlyList<SurahModel>> GetSurahsAsync(CancellationToken ct)
    {
        const string key = "knowledge:surahs";
        var cached = await GetAsync<IReadOnlyList<SurahModel>>(key, ct);
        if (cached is not null)
            return cached;

        await using var db = await _factory.CreateDbContextAsync(ct);
        var result = await db.Surahs
            .OrderBy(s => s.Number)
            .Select(s => new SurahModel
            {
                Id = s.Id,
                Number = s.Number,
                NameArabic = s.Namearabic,
                NameTransliteration = s.Nametransliteration,
                NameEnglish = s.Nameenglish,
                RevelationType = s.Revelationtype,
                TotalAyahs = s.Totalayahs,
                RevelationOrder = s.Revelationorder,
                Rukus = s.Rukus
            })
            .AsNoTracking()
            .ToListAsync(ct);

        await SetAsync(key, result, TimeSpan.FromHours(24), ct);
        return result;
    }

    public async Task<SurahModel?> GetSurahByNumberAsync(int number, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Surahs
            .Where(s => s.Number == number)
            .Select(s => new SurahModel
            {
                Id = s.Id,
                Number = s.Number,
                NameArabic = s.Namearabic,
                NameTransliteration = s.Nametransliteration,
                NameEnglish = s.Nameenglish,
                RevelationType = s.Revelationtype,
                TotalAyahs = s.Totalayahs,
                RevelationOrder = s.Revelationorder,
                Rukus = s.Rukus
            })
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<AyahModel>> GetAyahsAsync(int surahNumber, string language, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Ayahs
            .Where(a => a.Surah.Number == surahNumber)
            .OrderBy(a => a.Ayahnumber)
            .Take(MaxAyahs)
            .Select(a => new AyahModel
            {
                Id = a.Id,
                SurahNumber = a.Surah.Number,
                SurahName = a.Surah.Nametransliteration,
                AyahNumber = a.Ayahnumber,
                TextArabic = a.Textarabic,
                Translation = a.Translations
                    .Where(t => t.Language == language)
                    .Select(t => t.Text)
                    .FirstOrDefault(),
                TranslationLanguage = language,
                Juz = a.Juznumber,
                Manzil = a.Manzil,
                Ruku = a.Rukunumber,
                HizbQuarter = a.Hizbquarter,
                Sajda = a.Sajda,
                SajdaType = a.Sajdatype
            })
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<AyahModel?> GetAyahAsync(int surahNumber, int ayahNumber, string language, CancellationToken ct)
    {
        string key = $"knowledge:ayah:{surahNumber}:{ayahNumber}:{language}";
        var cached = await GetAsync<AyahModel>(key, ct);
        if (cached is not null)
            return cached;

        await using var db = await _factory.CreateDbContextAsync(ct);
        var result = await db.Ayahs
            .Where(a => a.Surah.Number == surahNumber && a.Ayahnumber == ayahNumber)
            .Select(a => new AyahModel
            {
                Id = a.Id,
                SurahNumber = a.Surah.Number,
                SurahName = a.Surah.Nametransliteration,
                AyahNumber = a.Ayahnumber,
                TextArabic = a.Textarabic ?? string.Empty,
                Translation = a.Translations
                    .Where(t => t.Language == language)
                    .Select(t => t.Text)
                    .FirstOrDefault() ?? string.Empty,
                Tafsir = a.Tafsirs
                    .Where(t => t.Language == language)
                    .Select(t => t.Text)
                    .FirstOrDefault() ?? string.Empty,
                TranslationLanguage = language,
                Juz = a.Juznumber,
                Manzil = a.Manzil,
                Ruku = a.Rukunumber,
                HizbQuarter = a.Hizbquarter,
                Sajda = a.Sajda,
                SajdaType = a.Sajdatype
            })
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);

        if (result is not null)
            await SetAsync(key, result, TimeSpan.FromHours(24), ct);
        return result;
    }

    public async Task<AyahMetadataModel?> GetAyahMetadataAsync(int surahNumber, int ayahNumber, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Ayahs
            .Where(a => a.Surah.Number == surahNumber && a.Ayahnumber == ayahNumber)
            .Select(a => new AyahMetadataModel
            {
                Juz = a.Juznumber,
                Manzil = a.Manzil,
                Ruku = a.Rukunumber,
                HizbQuarter = a.Hizbquarter,
                Sajda = a.Sajda,
                SajdaType = a.Sajdatype
            })
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<HadithBookModel>> GetHadithBooksAsync(CancellationToken ct)
    {
        const string key = "knowledge:hadith-books";
        var cached = await GetAsync<IReadOnlyList<HadithBookModel>>(key, ct);
        if (cached is not null)
            return cached;

        await using var db = await _factory.CreateDbContextAsync(ct);
        var result = await db.Hadithbooks
            .OrderBy(b => b.Id)
            .Select(b => new HadithBookModel
            {
                Id = b.Id,
                BookName = b.Bookname,
                WriterName = b.Writername,
                WriterDeath = b.Writerdeath,
                Slug = b.Slug,
                HadithsCount = b.Hadithscount,
                ChaptersCount = b.Chapterscount
            })
            .AsNoTracking()
            .ToListAsync(ct);

        await SetAsync(key, result, TimeSpan.FromHours(24), ct);
        return result;
    }

    public async Task<IReadOnlyList<HadithChapterModel>> GetChaptersAsync(int bookId, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Hadithchapters
            .Where(c => c.Bookid == bookId)
            .OrderBy(c => c.Chapternumber)
            .Select(c => new HadithChapterModel
            {
                Id = c.Id,
                BookId = c.Bookid,
                ChapterNumber = c.Chapternumber,
                TitleEnglish = c.Titleenglish,
                TitleArabic = c.Titlearabic,
                TitleUrdu = c.Titleurdu
            })
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<HadithModel>> GetHadithsAsync(int bookId, int? chapterId, string language, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var query = db.Hadiths
            .Where(h => h.Bookid == bookId)
            .OrderBy(h => h.Id) as IQueryable<Hadith>;

        if (chapterId.HasValue)
            query = query.Where(h => h.Chapterid == chapterId.Value);

        return await query
            .Select(h => new HadithModel
            {
                Id = h.Id,
                Book = h.Book.Bookname,
                Author = h.Book.Writername,
                ChapterTitle = h.Chapter.Titleenglish,
                HadithNumber = h.Hadithnumber,
                BookId = h.Bookid,
                ChapterId = h.Chapterid,
                Narrator = language == "ur" ? h.Narratorurdu
                         : language == "ar" ? h.Narratorarabic
                         : h.Narratorenglish,
                TextArabic = h.Textarabic,
                Translation = language == "ur" ? h.Texturdu
                            : language == "ar" ? h.Textarabic
                            : h.Textenglish,
                Grade = h.Grade,
                TranslationLanguage = language
            })
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<HadithModel?> GetHadithAsync(int bookId, string hadithNumber, string language, CancellationToken ct)
    {
        string key = $"knowledge:hadith:{bookId}:{hadithNumber}:{language}";
        var cached = await GetAsync<HadithModel>(key, ct);
        if (cached is not null)
            return cached;

        await using var db = await _factory.CreateDbContextAsync(ct);
        var result = await db.Hadiths
            .Where(h => h.Bookid == bookId && h.Hadithnumber == hadithNumber)
            .Select(h => new HadithModel
            {
                Id = h.Id,
                Book = h.Book.Bookname,
                Author = h.Book.Writername,
                ChapterTitle = h.Chapter.Titleenglish,
                HadithNumber = h.Hadithnumber,
                BookId = h.Bookid,
                ChapterId = h.Chapterid,
                Narrator = language == "ur" ? h.Narratorurdu
                         : language == "ar" ? h.Narratorarabic
                         : h.Narratorenglish,
                TextArabic = h.Textarabic,
                Translation = language == "ur" ? h.Texturdu
                            : language == "ar" ? h.Textarabic
                            : h.Textenglish,
                Grade = h.Grade,
                TranslationLanguage = language
            })
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);

        if (result is not null)
            await SetAsync(key, result, TimeSpan.FromHours(24), ct);
        return result;
    }

    public async Task<IReadOnlyList<AyahSearchResult>> SearchAyahsAsync(string term, string language, int limit, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(term))
            return Array.Empty<AyahSearchResult>();

        await using var db = await _factory.CreateDbContextAsync(ct);

        return await db.Ayahs
            .Where(a => a.Textarabic.Contains(term)
                     || a.Translations.Any(t => t.Language == language && t.Text.Contains(term)))
            .OrderBy(a => a.Surah.Number)
            .ThenBy(a => a.Ayahnumber)
            .Take(limit)
            .Select(a => new AyahSearchResult
            {
                SurahNumber = a.Surah.Number,
                AyahNumber = a.Ayahnumber,
                SurahName = a.Surah.Nametransliteration,
                Snippet = a.Translations
                    .Where(t => t.Language == language)
                    .Select(t => t.Text)
                    .FirstOrDefault() ?? a.Textarabic,
                Language = language
            })
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<HadithSearchResult>> SearchHadithsAsync(string term, string language, int limit, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(term))
            return Array.Empty<HadithSearchResult>();

        await using var db = await _factory.CreateDbContextAsync(ct);

        return await db.Hadiths
            .Where(h => (h.Textarabic != null && h.Textarabic.Contains(term))
                     || (language == "ur"
                         ? h.Texturdu != null && h.Texturdu.Contains(term)
                         : language == "ar"
                             ? h.Textarabic != null && h.Textarabic.Contains(term)
                             : h.Textenglish != null && h.Textenglish.Contains(term)))
            .OrderBy(h => h.Bookid)
            .ThenBy(h => h.Id)
            .Take(limit)
            .Select(h => new HadithSearchResult
            {
                BookId = h.Bookid,
                ChapterId = h.Chapterid,
                Book = h.Book.Bookname,
                HadithNumber = h.Hadithnumber,
                Snippet = (language == "ur" ? h.Texturdu
                            : language == "ar" ? h.Textarabic
                            : h.Textenglish) ?? string.Empty
            })
            .AsNoTracking()
            .ToListAsync(ct);
    }

    private async Task<T?> GetAsync<T>(string key, CancellationToken ct)
    {
        var bytes = await _cache.GetAsync(key, ct);
        return bytes is null ? default : JsonSerializer.Deserialize<T>(bytes, CacheJson);
    }

    private Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken ct)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(value, CacheJson);
        return _cache.SetAsync(key, bytes, new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = ttl
        }, ct);
    }
}
