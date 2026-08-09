using IslamCopilot.AI.Models;
using IslamCopilot.AI.Models.DTOs;
using IslamCopilot.AI.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace IslamCopilot.AI.Retrieval;

/// <summary>
/// Data access for the knowledge base through the app's scaffolded
/// <see cref="IslamCopilot.Server.Data.Data.IslamCopilotDbContext"/>.
/// Projections only — entities never leave this layer.
/// </summary>
public class Repository : IRepository
{
    private readonly IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> _factory;
    private const int MaxCount = 150;

    public Repository(IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> factory)
    {
        _factory = factory;
    }

    #region HYDRATE (for post-search hydration — replaces raw embedding chunks with actual data)
    public async Task<Dictionary<long, HadithContent>> HydrateHadithsAsync(
        List<long> hadithIds, string queryLanguage, CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        return await db.Hadiths
            .Where(h => hadithIds.Contains(h.Id))
            .Select(h => new
            {
                h.Id,
                Content = new HadithContent
                {
                    Book = h.Book.Bookname,
                    Author = h.Book.Writername,
                    ChapterTitle = h.Chapter.Titleenglish,
                    HadithNumber = h.Hadithnumber,

                    Arabic = h.Textarabic,

                    Translation = queryLanguage == "ur" ? h.Texturdu
                                : queryLanguage == "ar" ? h.Textarabic
                                : h.Textenglish,

                    TranslationLanguage = queryLanguage,

                    Narrator = queryLanguage == "ur" ? h.Narratorurdu
                             : queryLanguage == "ar" ? h.Narratorarabic
                             : h.Narratorenglish,

                    Grade = h.Grade,
                    BookId = h.Book.Id,
                    ChapterId = h.Chapter.Id
                }
            })
            .AsNoTracking()
            .ToDictionaryAsync(x => x.Id, x => x.Content, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Dictionary<long, AyahContent>> HydrateAyahsAsync(
        List<long> ayahIds, string queryLanguage, CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        return await db.Ayahs
            .Where(a => ayahIds.Contains(a.Id))
            .Select(a => new
            {
                a.Id,
                Content = new AyahContent
                {
                    SurahNumber = a.Surah.Number,
                    SurahName = a.Surah.Nametransliteration,
                    AyahNumber = a.Ayahnumber,
                    Arabic = a.Textarabic,
                    Translation = a.Translations
                        .Where(t => t.Language == queryLanguage)
                        .Select(t => t.Text)
                        .FirstOrDefault(),
                    TranslationLanguage = queryLanguage,
                    Tafsir = a.Tafsirs
                        .Where(t => t.Language == queryLanguage)
                        .Select(t => t.Text)
                        .FirstOrDefault()
                }
            })
            .AsNoTracking()
            .ToDictionaryAsync(x => x.Id, x => x.Content, cancellationToken)
            .ConfigureAwait(false);
    }
    #endregion

    #region COUNT (for pipeline estimator — lightweight, no materialization)
    public async Task<int> CountAyahsAsync(QueryEntities qe, CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var query = db.Ayahs.AsQueryable();
        if (qe.Surah is not null)
            query = query.Where(a => a.Surah.Number == qe.Surah);
        if (qe.Ayah is not null)
            query = query.Where(a => a.Ayahnumber == qe.Ayah);
        if (qe.Juz is not null)
            query = query.Where(a => a.Juznumber == qe.Juz);
        if (qe.Manzil is not null)
            query = query.Where(a => a.Manzil == qe.Manzil);
        if (qe.Ruku is not null)
            query = query.Where(a => a.Rukunumber == qe.Ruku);

        return await query.CountAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<int> CountHadithsAsync(QueryEntities qe, CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var query = db.Hadiths.AsQueryable();
        if (!string.IsNullOrWhiteSpace(qe.Book))
            query = query.Where(x => x.Book.Bookname == qe.Book);
        if (!string.IsNullOrWhiteSpace(qe.Topic))
            query = query.Where(x => x.Chapter.Titleenglish == qe.Topic);
        if (qe.Chapter is not null)
            query = query.Where(x => x.Chapter.Chapternumber == qe.Chapter);
        if (!string.IsNullOrWhiteSpace(qe.HadithNumber))
            query = query.Where(x => x.Hadithnumber == qe.HadithNumber);
        if (!string.IsNullOrWhiteSpace(qe.Scholar))
            query = query.Where(x => x.Book.Writername.Contains(qe.Scholar));

        return await query.CountAsync(cancellationToken).ConfigureAwait(false);
    }
    #endregion

    #region GET DATA
    public async Task<IEnumerable<IKnowledgeContent>> GetAyahAsync(QueryEntities qe, string queryLanguage, CancellationToken cancellationToken, int maxCount = 150)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var query = db.Ayahs.AsQueryable();
        if (qe.Surah is not null)
            query = query.Where(a => a.Surah.Number == qe.Surah);
        if (qe.Ayah is not null)
            query = query.Where(a => a.Ayahnumber == qe.Ayah);
        if (qe.Juz is not null)
            query = query.Where(a => a.Juznumber == qe.Juz);
        if (qe.Manzil is not null)
            query = query.Where(a => a.Manzil == qe.Manzil);
        if (qe.Ruku is not null)
            query = query.Where(a => a.Rukunumber == qe.Ruku);

        IEnumerable<AyahContent> result = await query.Select(a => new AyahContent
        {
            SurahNumber = a.Surah.Number,
            SurahName = a.Surah.Nametransliteration,
            AyahNumber = a.Ayahnumber,
            Arabic = a.Textarabic,
            Translation = a.Translations
                  .Where(t => t.Language == queryLanguage)
                  .Select(t => t.Text)
                  .FirstOrDefault(),
            TranslationLanguage = queryLanguage,
            Tafsir = a.Tafsirs
                  .Where(t => t.Language == queryLanguage)
                  .Select(t => t.Text)
                  .FirstOrDefault()
        })
          .OrderBy(a => a.AyahNumber)
          .AsNoTracking()
          .Take(maxCount)
          .ToListAsync(cancellationToken);

        return result;
    }

    public async Task<IEnumerable<IKnowledgeContent>> GetHadithAsync(QueryEntities qe, string queryLanguage, CancellationToken cancellationToken, int maxCount = 150)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var query = db.Hadiths.AsQueryable();

        if (!string.IsNullOrWhiteSpace(qe.Book))
            query = query.Where(x => x.Book.Bookname == qe.Book);
        if (!string.IsNullOrWhiteSpace(qe.Topic))
            query = query.Where(x => x.Chapter.Titleenglish == qe.Topic);
        if (qe.Chapter is not null)
            query = query.Where(x => x.Chapter.Chapternumber == qe.Chapter);
        if (!string.IsNullOrWhiteSpace(qe.HadithNumber))
            query = query.Where(x => x.Hadithnumber == qe.HadithNumber);
        if (!string.IsNullOrWhiteSpace(qe.Scholar))
            query = query.Where(x => x.Book.Writername.Contains(qe.Scholar));

        var result = await query
            .Select(x => new HadithContent
            {
                Book = x.Book.Bookname,
                Author = x.Book.Writername,
                ChapterTitle = x.Chapter.Titleenglish,
                HadithNumber = x.Hadithnumber,
                Arabic = x.Textarabic,
                Translation = queryLanguage == "ur"
                                ? x.Texturdu
                                : queryLanguage == "ar"
                                    ? x.Textarabic
                                    : x.Textenglish,
                Narrator = queryLanguage == "ur"
                                ? x.Narratorurdu
                                : queryLanguage == "ar"
                                    ? x.Narratorarabic
                                    : x.Narratorenglish,
                TranslationLanguage = queryLanguage,
                Grade = x.Grade,
                BookId = x.Book.Id,
                ChapterId = x.Chapter.Id
            })
            .AsNoTracking()
            .Take(maxCount)
            .ToListAsync(cancellationToken);

        return result;
    }

    public async Task ApplyTranslationAsync(List<EmbeddingRetrievalContent> contents, string queryLanguage, EmbeddingSourceType sourceType, CancellationToken cancellationToken = default)
    {
        if (queryLanguage == LanguageToCode(QueryLanguage.English))
            return; // content already in English, nothing to do

        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var sourceIds = contents.Select(c => c.SourceId).ToList();

        switch (sourceType)
        {
            case EmbeddingSourceType.Ayah:
                {
                    var translations = await db.Translations
                        .Where(t => sourceIds.Contains(t.Ayahid) && t.Language == queryLanguage)
                        .Select(t => new { t.Ayahid, t.Text })
                        .AsNoTracking()
                        .ToListAsync(cancellationToken)
                        .ConfigureAwait(false);

                    var translationMap = translations.ToDictionary(t => t.Ayahid, t => t.Text);

                    foreach (var content in contents)
                    {
                        if (translationMap.TryGetValue(content.SourceId, out var translation))
                            content.Translation = translation;
                    }
                    break;
                }

            case EmbeddingSourceType.Hadith:
                {
                    var hadiths = await db.Hadiths
                        .Where(h => sourceIds.Contains(h.Id))
                        .Select(h => new
                        {
                            h.Id,
                            TextUrdu = h.Texturdu,
                            TextArabic = h.Textarabic
                        })
                        .AsNoTracking()
                        .ToListAsync(cancellationToken)
                        .ConfigureAwait(false);

                    var hadithMap = hadiths.ToDictionary(h => h.Id);

                    foreach (var content in contents)
                    {
                        if (!hadithMap.TryGetValue(content.SourceId, out var hadith))
                            continue;

                        var translated = queryLanguage switch
                        {
                            "ur" => hadith.TextUrdu,
                            "ar" => hadith.TextArabic,
                            _ => null
                        };

                        if (!string.IsNullOrWhiteSpace(translated))
                            content.Translation = translated;
                    }
                    break;
                }
        }
    }
    #endregion

    #region GET METADATA
    public async Task<Dictionary<string, object>> GetAyahMetadataAsync(QueryEntities qe, CancellationToken cancellationToken)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var ayah = await db.Ayahs
            .Where(a =>
                a.Surah.Number == qe.Surah &&
                a.Ayahnumber == qe.Ayah)
            .Select(a => new
            {
                a.Juznumber,
                a.Manzil,
                a.Rukunumber,
                a.Hizbquarter,
                a.Sajda,
                a.Sajdatype
            })
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        if (ayah is null)
            return [];

        return new Dictionary<string, object>
        {
            ["Juz"] = ayah.Juznumber,
            ["Manzil"] = ayah.Manzil,
            ["Ruku"] = ayah.Rukunumber,
            ["HizbQuarter"] = ayah.Hizbquarter,
            ["Sajda"] = ayah.Sajda,
            ["SajdaType"] = ayah.Sajdatype ?? string.Empty
        };
    }

    public async Task<Dictionary<string, object>> GetBoundaryMetadataAsync(QueryEntities qe, CancellationToken cancellationToken)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var query = db.Quranmetadata.AsQueryable();

        if (qe.Juz is not null)
            query = query.Where(x =>
                x.Type == MetadataType.Juz.ToString() &&
                x.Number == qe.Juz);

        if (qe.Manzil is not null)
            query = query.Where(x =>
                x.Type == MetadataType.Manzil.ToString() &&
                x.Number == qe.Manzil);

        if (qe.Ruku is not null)
            query = query.Where(x =>
                x.Type == MetadataType.Ruku.ToString() &&
                x.Number == qe.Ruku);

        return await query
            .Select(x => new
            {
                x.Type,
                x.Number,
                Surah = x.Surah.Number,
                Ayah = x.Ayah.Ayahnumber
            })
            .ToDictionaryAsync(
                x => $"{x.Type}_{x.Number}",
                x => (object)$"Starts at {x.Surah}:{x.Ayah}",
                cancellationToken);
    }
    #endregion

    #region BOOK DETECTION
    public async Task<string?> DetectBookNameAsync(string query, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
            return null;

        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var queryLower = query.ToLowerInvariant();

        var books = await db.Hadithbooks
            .Select(b => new { b.Bookname, b.Slug })
            .AsNoTracking()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        foreach (var book in books)
        {
            if (string.IsNullOrWhiteSpace(book.Bookname) || string.IsNullOrWhiteSpace(book.Slug))
                continue;

            // Match on a normalized form of the book name (e.g. "Sahih Muslim",
            // "Sahih al-Bukhari") and its slug (e.g. "sahih-muslim", "bukhari").
            if (queryLower.Contains(book.Bookname.ToLowerInvariant()) ||
                queryLower.Contains(book.Slug.Replace("-", " ").ToLowerInvariant()) ||
                queryLower.Contains(book.Slug.ToLowerInvariant()))
            {
                return book.Bookname;
            }
        }

        return null;
    }
    #endregion

    #region GET ALIASES
    public async Task<string> GetAliasesAsync(long id, EmbeddingSourceType sourceType, CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        switch (sourceType)
        {
            case EmbeddingSourceType.HadithBook:
                return await db.Hadithbooks.Where(x => x.Id == id).Select(x => x.Bookname).AsNoTracking().FirstAsync(cancellationToken).ConfigureAwait(false);
            case EmbeddingSourceType.HadithChapter:
                return await db.Hadithchapters.Where(x => x.Id == id).Select(x => x.Titleenglish).AsNoTracking().FirstAsync(cancellationToken).ConfigureAwait(false);
            case EmbeddingSourceType.Scholar:
                return await db.Hadithbooks.Where(x => x.Id == id).Select(x => x.Writername).AsNoTracking().FirstAsync(cancellationToken).ConfigureAwait(false);
            default:
                return string.Empty;
        }
    }
    #endregion

    private static string LanguageToCode(QueryLanguage language)
        => language switch
        {
            QueryLanguage.English => "en",
            QueryLanguage.Urdu => "ur",
            QueryLanguage.Arabic => "ar",
            _ => "en"
        };
}
