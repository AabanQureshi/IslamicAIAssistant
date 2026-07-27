using IslamCopilot.Core.ChatClients;
using IslamCopilot.Core.Data;
using IslamCopilot.Core.Extensions;
using IslamCopilot.Core.Models.Entities;
using IslamCopilot.Core.Models.Enums;
using IslamCopilot.Core.Utilities;
using Microsoft.EntityFrameworkCore;
using Pgvector;
using System.Diagnostics;

namespace IslamCopilot.Core.Ingestion;

public class IngestionService
{
    private readonly IslamicDbContext _context;
    private readonly EmbeddingGenerator _embeddingGenerator;
    private readonly Stopwatch _sw = new();

    private const int PageSize = 50;
    private const int BatchSize = 100;

    public IngestionService(IslamicDbContext context, EmbeddingGenerator embeddingGenerator)
    {
        _context = context;
        _embeddingGenerator = embeddingGenerator;
    }

    // ---------------------------------------------------------------
    // Public orchestrator
    // ---------------------------------------------------------------
    public async Task RunAsync(
        IEnumerable<EmbeddingSourceType>? sourceTypes = null,
        CancellationToken cancellationToken = default)
    {
        _sw.Restart();

        var types = sourceTypes?.ToHashSet()
            ?? Enum.GetValues<EmbeddingSourceType>().ToHashSet();

        if (types.Contains(EmbeddingSourceType.Ayah))
        {
            Console.WriteLine("Ingesting Ayahs...");
            await IngestAyahsAsync(cancellationToken).ConfigureAwait(false);
        }
        if (types.Contains(EmbeddingSourceType.Hadith))
        {
            Console.WriteLine("Ingesting Hadiths...");
            await IngestHadithsAsync(cancellationToken).ConfigureAwait(false);
        }
        if (types.Contains(EmbeddingSourceType.Surah))
        {
            Console.WriteLine("Ingesting Surah aliases...");
            await IngestSurahAliasesAsync(cancellationToken).ConfigureAwait(false);
        }
        if (types.Contains(EmbeddingSourceType.HadithBook))
        {
            Console.WriteLine("Ingesting HadithBook aliases...");
            await IngestHadithBookAliasesAsync(cancellationToken).ConfigureAwait(false);
        }
        if (types.Contains(EmbeddingSourceType.HadithChapter))
        {
            Console.WriteLine("Ingesting HadithChapter titles...");
            await IngestHadithChaptersAsync(cancellationToken).ConfigureAwait(false);
        }

        _sw.Stop();
        Console.WriteLine($"Ingestion complete in {_sw.Elapsed}");
    }

    // ---------------------------------------------------------------
    // Ayah ingestion
    // ---------------------------------------------------------------
    private async Task IngestAyahsAsync(CancellationToken cancellationToken)
    {
        var language = HelperMethods.LanguageToCode(QueryLanguage.English);
        var sourceType = EmbeddingSourceType.Ayah.ToString();

        var batch = new List<Embedding>(BatchSize);
        int total = 0;
        int skipped = 0;
        long lastId = 0;

        while (true)
        {
            var page = await _context.Ayahs
                .Where(a => a.Id > lastId)
                .OrderBy(a => a.Id)
                .Take(PageSize)
                .Select(a => new
                {
                    a.Id,
                    SurahName = a.Surah.Nametransliteration,
                    SurahNumber = a.Surah.Number,
                    AyahNumber = a.Ayahnumber,
                    Text = a.Translations
                        .Where(t => t.Language == language)
                        .Select(t => t.Text)
                        .FirstOrDefault() ?? string.Empty,
                    Tafsir = a.Tafsirs
                        .Where(t => t.Language == language)
                        .Select(t => t.Text)
                        .FirstOrDefault() ?? string.Empty
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            if (page.Count == 0) break;

            // Check only this page's IDs — no upfront HashSet that grows unbounded.
            var pageIds = page.Select(p => p.Id).ToList();
            var alreadyEmbedded = await _context.Embeddings
                .Where(e => e.Sourcetype == sourceType && pageIds.Contains(e.Sourceid))
                .Select(e => e.Sourceid)
                .ToHashSetAsync(cancellationToken)
                .ConfigureAwait(false);

            foreach (var ayah in page)
            {
                if (alreadyEmbedded.Contains(ayah.Id)) { skipped++; continue; }

                if (string.IsNullOrWhiteSpace(ayah.Text))
                {
                    Console.Error.WriteLine(
                        $"  WARNING: Surah {ayah.SurahNumber} Ayah {ayah.AyahNumber} has no English translation, skipping.");
                    skipped++;
                    continue;
                }

                var content = $"""
                                Quran
                                
                                Surah: {ayah.SurahName}
                                Chapter: {ayah.SurahNumber}
                                Verse: {ayah.AyahNumber}
                                
                                Translation:
                                {ayah.Text}
                                
                                Tafsir:
                                {ayah.Tafsir}
                                """;
                total += await EmbedAndBatchAsync(content, sourceType, ayah.Id, batch, cancellationToken)
                    .ConfigureAwait(false);
            }

            lastId = page[^1].Id;

            if (total > 0 && total % 500 == 0)
                Console.WriteLine($"  {total} ayahs embedded... [{_sw.Elapsed}]");

            if (page.Count < PageSize) break;
        }

        await FlushBatchAsync(batch, cancellationToken).ConfigureAwait(false);
        Console.WriteLine($"  Ayah ingestion complete: {total} embedded, {skipped} skipped.");
    }

    // ---------------------------------------------------------------
    // Hadith ingestion
    // ---------------------------------------------------------------
    private async Task IngestHadithsAsync(CancellationToken cancellationToken)
    {
        var sourceType = EmbeddingSourceType.Hadith.ToString();

        var batch = new List<Embedding>(BatchSize);
        int total = 0;
        int skipped = 0;
        long lastId = 0;

        while (true)
        {
            var page = await _context.Hadiths
                .Where(h => h.Id > lastId && h.Book.Hadithscount > 0)
                .OrderBy(h => h.Id)
                .Take(PageSize)
                .Select(h => new
                {
                    h.Id,
                    ChapterTitle = h.Chapter.Titleenglish,
                    TextEnglish = h.Textenglish,
                    TextUrdu = h.Texturdu
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            if (page.Count == 0) break;

            // Per-page existence check — stays O(PageSize) in memory forever.
            var pageIds = page.Select(p => p.Id).ToList();
            var alreadyEmbedded = await _context.Embeddings
                .Where(e => e.Sourcetype == sourceType && pageIds.Contains(e.Sourceid))
                .Select(e => e.Sourceid)
                .ToHashSetAsync(cancellationToken)
                .ConfigureAwait(false);

            foreach (var hadith in page)
            {
                if (alreadyEmbedded.Contains(hadith.Id)) { skipped++; continue; }

                var text = !string.IsNullOrWhiteSpace(hadith.TextEnglish)
                            ? hadith.TextEnglish
                            : hadith.TextUrdu;

                if (string.IsNullOrWhiteSpace(text))
                {
                    Console.Error.WriteLine($"  WARNING: Hadith Id {hadith.Id} has no English or Urdu text, skipping.");
                    skipped++;
                    continue;
                }

                var content = string.IsNullOrWhiteSpace(hadith.ChapterTitle)
                    ? text.Trim()
                    : $"Chapter: {hadith.ChapterTitle}. {text.Trim()}";

                total += await EmbedAndBatchAsync(content, sourceType, hadith.Id, batch, cancellationToken)
                    .ConfigureAwait(false);
            }

            lastId = page[^1].Id;

            if (total > 0 && total % 500 == 0)
                Console.WriteLine($"  {total} hadiths embedded... [{_sw.Elapsed}]");

            if (page.Count < PageSize) break;
        }

        await FlushBatchAsync(batch, cancellationToken).ConfigureAwait(false);
        Console.WriteLine($"  Hadith ingestion complete: {total} embedded, {skipped} skipped.");
    }

    // ---------------------------------------------------------------
    // Surah alias ingestion — one embedding per alias
    // ---------------------------------------------------------------
    private async Task IngestSurahAliasesAsync(CancellationToken cancellationToken)
    {
        var sourceType = EmbeddingSourceType.Surah.ToString();

        var surahs = await _context.Surahs
            .OrderBy(s => s.Number)
            .Select(s => new
            {
                s.Id,
                s.Number,
                s.Nametransliteration,
                s.Nameenglish,
                s.Namearabic
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var batch = new List<Embedding>(BatchSize);
        int total = 0;
        int skipped = 0;

        foreach (var surah in surahs)
        {
            var aliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            surah.Nametransliteration,
            surah.Nameenglish,
            surah.Namearabic,
            $"Surah {surah.Nametransliteration}",
            $"Surah {surah.Nameenglish}",
            surah.Number.ToString()
        };

            foreach (var alias in aliases.Where(a => !string.IsNullOrWhiteSpace(a)))
            {
                bool exists = await _context.Embeddings
                    .AsNoTracking()
                    .AnyAsync(e =>
                        e.Sourcetype == sourceType &&
                        e.Sourceid == surah.Id &&
                        e.Content == alias,
                        cancellationToken)
                    .ConfigureAwait(false);

                if (exists)
                {
                    skipped++;
                    continue;
                }

                total += await EmbedAndBatchAsync(
                    alias,
                    sourceType,
                    surah.Id,
                    batch,
                    cancellationToken).ConfigureAwait(false);
            }
        }

        await FlushBatchAsync(batch, cancellationToken).ConfigureAwait(false);

        Console.WriteLine($"  Surah alias ingestion complete: {total} embedded, {skipped} skipped.");
    }

    // ---------------------------------------------------------------
    // HadithBook alias ingestion — one embedding per alias
    // ---------------------------------------------------------------
    private async Task IngestHadithBookAliasesAsync(CancellationToken cancellationToken)
    {
        var sourceType = EmbeddingSourceType.HadithBook.ToString();

        var books = await _context.Hadithbooks
            .OrderBy(b => b.Id)
            .Select(b => new
            {
                b.Id,
                b.Bookname,
                b.Slug
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var batch = new List<Embedding>(BatchSize);
        int total = 0;
        int skipped = 0;

        foreach (var book in books)
        {
            var aliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            book.Bookname
        };

            if (KnownBookAliases.TryGetValue(book.Slug, out var known))
            {
                foreach (var alias in known)
                    aliases.Add(alias);
            }

            foreach (var alias in aliases.Where(a => !string.IsNullOrWhiteSpace(a)))
            {
                bool exists = await _context.Embeddings
                    .AsNoTracking()
                    .AnyAsync(e =>
                        e.Sourcetype == sourceType &&
                        e.Sourceid == book.Id &&
                        e.Content == alias,
                        cancellationToken)
                    .ConfigureAwait(false);

                if (exists)
                {
                    skipped++;
                    continue;
                }

                total += await EmbedAndBatchAsync(
                    alias,
                    sourceType,
                    book.Id,
                    batch,
                    cancellationToken).ConfigureAwait(false);
            }
        }

        await FlushBatchAsync(batch, cancellationToken).ConfigureAwait(false);

        Console.WriteLine($"  HadithBook alias ingestion complete: {total} embedded, {skipped} skipped.");
    }

    // ---------------------------------------------------------------
    // HadithBook alias ingestion — small fixed set, single fetch is fine
    // ---------------------------------------------------------------
    private async Task IngestHadithChaptersAsync(CancellationToken cancellationToken)
    {
        var sourceType = EmbeddingSourceType.HadithChapter.ToString();

        var batch = new List<Embedding>(BatchSize);
        int total = 0;
        int skipped = 0;
        long lastId = 0;

        while (true)
        {
            var page = await _context.Hadithchapters
                .Where(c => c.Id > lastId)
                .OrderBy(c => c.Id)
                .Take(PageSize)
                .Select(c => new
                {
                    c.Id,
                    BookName = c.Book.Bookname,
                    TitleEnglish = c.Titleenglish,
                    TitleArabic = c.Titlearabic
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            if (page.Count == 0) break;

            var pageIds = page.Select(p => (long)p.Id).ToList();
            var alreadyEmbedded = await _context.Embeddings
                .Where(e => e.Sourcetype == sourceType && pageIds.Contains(e.Sourceid))
                .Select(e => e.Sourceid)
                .ToHashSetAsync(cancellationToken)
                .ConfigureAwait(false);

            foreach (var chapter in page)
            {
                if (alreadyEmbedded.Contains(chapter.Id)) { skipped++; continue; }

                if (string.IsNullOrWhiteSpace(chapter.TitleEnglish))
                {
                    Console.Error.WriteLine(
                        $"  WARNING: Chapter Id {chapter.Id} has no English title, skipping.");
                    skipped++;
                    continue;
                }

                // Compact alias doc — book name gives context so "Prayer" in Bukhari
                // and "Prayer" in Muslim embed with slightly different neighbourhood.
                var content = $"{chapter.BookName}, chapter: {chapter.TitleEnglish}.";
                if (!string.IsNullOrWhiteSpace(chapter.TitleArabic))
                    content += $" Arabic: {chapter.TitleArabic}.";

                total += await EmbedAndBatchAsync(content, sourceType, chapter.Id, batch, cancellationToken)
                    .ConfigureAwait(false);
            }

            lastId = page[^1].Id;

            if (page.Count < PageSize) break;
        }

        await FlushBatchAsync(batch, cancellationToken).ConfigureAwait(false);
        Console.WriteLine($"  HadithChapter ingestion complete: {total} embedded, {skipped} skipped.");
    }
    // ---------------------------------------------------------------
    // Shared core: chunk → embed → add to batch → flush if full.
    // Returns the number of rows flushed this call.
    // ---------------------------------------------------------------
    private async Task<int> EmbedAndBatchAsync(
        string content,
        string sourceType,
        long sourceId,
        List<Embedding> batch,
        CancellationToken cancellationToken)
    {
        var chunks = TextChunker.Chunk(content);
        int flushed = 0;

        foreach (var chunk in chunks)
        {
            Console.WriteLine($"{sourceType} - {sourceId}: text length {chunk.Length}");
            var vector = await _embeddingGenerator.EmbedPassageAsync(chunk, cancellationToken)
                .ConfigureAwait(false);

            batch.Add(new Embedding
            {
                Sourceid = sourceId,
                Sourcetype = sourceType,
                Model = _embeddingGenerator.Model!,
                Content = chunk,
                Vector = new Vector(vector),
                Createdat = DateTime.UtcNow
            });

            if (batch.Count >= BatchSize)
            {
                await FlushBatchAsync(batch, cancellationToken).ConfigureAwait(false);
                flushed += BatchSize;
            }
        }

        return flushed;
    }

    // ---------------------------------------------------------------
    // Persists current batch and clears the EF change tracker so
    // float[4096] vectors are released from memory immediately.
    // Without ChangeTracker.Clear(), EF holds every flushed Embedding
    // as 'Unchanged' in memory for the lifetime of the DbContext —
    // across 40K hadiths that's ~640MB of vectors that never get GC'd.
    // ---------------------------------------------------------------
    private async Task FlushBatchAsync(List<Embedding> batch, CancellationToken cancellationToken)
    {
        if (batch.Count == 0) return;
        await _context.Embeddings.AddRangeAsync(batch, cancellationToken).ConfigureAwait(false);
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        Console.WriteLine($"Successfully saved {batch.Count} last one was {batch[^1].Sourcetype}-{batch[^1].Sourceid}");
        _context.ChangeTracker.Clear();
        batch.Clear();
    }

    // ---------------------------------------------------------------
    // Cleanup: remove embeddings whose source hadith is only a
    // chain-reference ("A similar hadith has been narrated by…")
    // These pollute vector search results with useless entries.
    // ---------------------------------------------------------------
    public async Task CleanupChainReferenceEmbeddingsAsync(CancellationToken cancellationToken = default)
    {
        _sw.Restart();
        Console.WriteLine("Cleaning up chain-reference embeddings...");

        var hadithSource = EmbeddingSourceType.Hadith.ToString();

        // Patterns that indicate a chain-reference (no actual hadith content)
        string[] chainPatterns =
        [
            "similar hadith",
            "another hadith",
            "same chain of transmitters",
            "similar chain of transmitters",
            "another chain of transmitters",
            "in this isnad",
            "in the meaning of",
            "through another chain",
            "through the same chain",
            "with the same chain",
            "with a similar chain",
            "with this chain",
            "similar to no",
            "similar to no.",
            "mursal report",
            "mursal, report",
            "a similar, mursal",
            "was narrated from",
            "has been narrated from",
            "quoted the same",
            "in connection with",
            "report was narrated"
        ];

        // Find hadith IDs whose English text is purely chain-reference
        var chainRefHadithIds = await _context.Hadiths
            .Where(h => h.Textenglish != null && chainPatterns.Any(p => h.Textenglish.Contains(p)))
            .Select(h => h.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        Console.WriteLine($"  Found {chainRefHadithIds.Count} hadiths with chain-reference translations.");

        if (chainRefHadithIds.Count == 0)
        {
            _sw.Stop();
            Console.WriteLine("  Nothing to clean up.");
            return;
        }

        // Find embeddings that reference those hadith IDs
        var embeddingsToDelete = await _context.Embeddings
            .Where(e => e.Sourcetype == hadithSource && chainRefHadithIds.Contains(e.Sourceid))
            .Select(e => e.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        Console.WriteLine($"  Found {embeddingsToDelete.Count} embeddings to delete.");

        if (embeddingsToDelete.Count == 0)
        {
            _sw.Stop();
            Console.WriteLine("  No matching embeddings found.");
            return;
        }

        // Batch delete (EF Core doesn't support bulk delete efficiently,
        // so we chunk it)
        const int batchSize = 1000;
        for (int i = 0; i < embeddingsToDelete.Count; i += batchSize)
        {
            var batch = embeddingsToDelete.Skip(i).Take(batchSize).ToList();
            await _context.Embeddings
                .Where(e => batch.Contains(e.Id))
                .ExecuteDeleteAsync(cancellationToken)
                .ConfigureAwait(false);

            Console.WriteLine($"  Deleted batch {i / batchSize + 1} ({batch.Count} embeddings)...");
        }

        _sw.Stop();
        Console.WriteLine($"Chain-reference cleanup complete: {embeddingsToDelete.Count} embeddings deleted in {_sw.Elapsed}");
    }

    // ---------------------------------------------------------------
    // Known name variants per book slug.
    // ---------------------------------------------------------------
    private static readonly Dictionary<string, string[]> KnownBookAliases =
    new(StringComparer.OrdinalIgnoreCase)
    {
        ["sahih-bukhari"] =
    [
        "Sahih al-Bukhari",
        "Sahih Bukhari",
        "Bukhari",
        "Bukhari Sharif",
        "صحيح البخاري",
        "بخاری",
        "Al-Jami al-Sahih"
    ],

        ["sahih-muslim"] =
    [
        "Sahih Muslim",
        "Muslim",
        "Muslim Sharif",
        "صحيح مسلم",
        "مسلم"
    ],

        ["jami-at-tirmidhi"] =
    [
        "Jami Tirmidhi",
        "Jami al-Tirmidhi",
        "Jami' Al-Tirmidhi",
        "Tirmidhi",
        "Tirmizi",
        "جامع الترمذي",
        "ترمذی"
    ],

        ["sunan-abu-dawud"] =
    [
        "Sunan Abu Dawood",
        "Sunan Abu Dawud",
        "Abu Dawood",
        "Abu Dawud",
        "سنن أبي داود",
        "ابو داؤد"
    ],

        ["sunan-an-nasai"] =
    [
        "Sunan an-Nasa'i",
        "Sunan An-Nasai",
        "Sunan An-Nasa'i",
        "Nasai",
        "Nasaai",
        "An-Nasai",
        "سنن النسائي",
        "نسائی"
    ],

        ["sunan-ibn-majah"] =
    [
        "Sunan Ibn Majah",
        "Sunan Ibn-e-Majah",
        "Ibn Majah",
        "Ibn Maja",
        "سنن ابن ماجه",
        "ابن ماجہ"
    ],

        ["mishkat-al-masabih"] =
    [
        "Mishkat",
        "Mishkat al-Masabih",
        "مشكاة المصابيح"
    ],

        ["musnad-ahmad"] =
    [
        "Musnad Ahmad",
        "Musnad Imam Ahmad",
        "مسند أحمد"
    ],

        ["al-silsila-sahiha"] =
    [
        "Al-Silsila Sahiha",
        "Silsilah Sahihah",
        "Silsila Sahiha",
        "السلسلة الصحيحة"
    ]
    };
}