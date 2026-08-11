using IslamCopilot.AI.ChatClients;
using IslamCopilot.AI.Extensions;
using IslamCopilot.AI.Models.Enums;
using IslamCopilot.AI.Utilities;
using IslamCopilot.Server.Data.EF;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Pgvector;
using System.Diagnostics;

namespace IslamCopilot.AI.Ingestion;

public class IngestionService : IIngestionService
{
    private readonly IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> _factory;
    private readonly IEmbeddingGenerator _embeddingGenerator;
    private readonly ILogger<IngestionService> _logger;
    private readonly Stopwatch _sw = new();

    private const int PageSize = 50;
    private const int BatchSize = 100;

    public IngestionService(
        IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> factory,
        IEmbeddingGenerator embeddingGenerator,
        ILogger<IngestionService> logger)
    {
        _factory = factory;
        _embeddingGenerator = embeddingGenerator;
        _logger = logger;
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
            _logger.LogInformation("Ingesting Ayahs...");
            await IngestAyahsAsync(cancellationToken).ConfigureAwait(false);
        }
        if (types.Contains(EmbeddingSourceType.Hadith))
        {
            _logger.LogInformation("Ingesting Hadiths...");
            await IngestHadithsAsync(cancellationToken).ConfigureAwait(false);
        }
        if (types.Contains(EmbeddingSourceType.Surah))
        {
            _logger.LogInformation("Ingesting Surah aliases...");
            await IngestSurahAliasesAsync(cancellationToken).ConfigureAwait(false);
        }
        if (types.Contains(EmbeddingSourceType.HadithBook))
        {
            _logger.LogInformation("Ingesting HadithBook aliases...");
            await IngestHadithBookAliasesAsync(cancellationToken).ConfigureAwait(false);
        }
        if (types.Contains(EmbeddingSourceType.HadithChapter))
        {
            _logger.LogInformation("Ingesting HadithChapter titles...");
            await IngestHadithChaptersAsync(cancellationToken).ConfigureAwait(false);
        }
        if (types.Contains(EmbeddingSourceType.Tafsir))
        {
            _logger.LogInformation("Ingesting Tafsirs...");
            await IngestTafsirsAsync(cancellationToken).ConfigureAwait(false);
        }
        if (types.Contains(EmbeddingSourceType.Scholar))
        {
            _logger.LogInformation("Ingesting Scholars (hadith-book writers)...");
            await IngestScholarsAsync(cancellationToken).ConfigureAwait(false);
        }

        _sw.Stop();
        _logger.LogInformation("Ingestion complete in {Elapsed}", _sw.Elapsed);
    }

    // ---------------------------------------------------------------
    // Ayah ingestion
    // ---------------------------------------------------------------
    private async Task IngestAyahsAsync(CancellationToken cancellationToken)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var language = QueryLanguage.English.LanguageToCode();
        var sourceType = EmbeddingSourceType.Ayah.ToString();

        var batch = new List<Embedding>(BatchSize);
        int total = 0;
        int skipped = 0;
        long lastId = 0;

        while (true)
        {
            var page = await db.Ayahs
                .Where(a => a.Id > lastId)
                .OrderBy(a => a.Id)
                .Take(PageSize)
                .Select(a => new
                {
                    a.Id,
                    SurahName = a.Surah.Nametransliteration,
                    SurahNumber = a.Surah.Number,
                    AyahNumber = a.Ayahnumber,
                    Arabic = a.Textarabic,
                    Text = a.Translations
                        .Where(t => t.Language == language)
                        .Select(t => t.Text)
                        .FirstOrDefault() ?? string.Empty,
                    Urdu = a.Translations
                        .Where(t => t.Language == "ur")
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
            var pageIds = page.Select(p => (long)p.Id).ToList();
            var alreadyEmbedded = await db.Embeddings
                .Where(e => e.Sourcetype == sourceType && pageIds.Contains(e.Sourceid))
                .Select(e => e.Sourceid)
                .ToHashSetAsync(cancellationToken)
                .ConfigureAwait(false);

            foreach (var ayah in page)
            {
                if (alreadyEmbedded.Contains(ayah.Id)) { skipped++; continue; }

                if (string.IsNullOrWhiteSpace(ayah.Text) && string.IsNullOrWhiteSpace(ayah.Urdu))
                {
                    _logger.LogWarning(
                        "Surah {Surah} Ayah {Ayah} has no English or Urdu translation, skipping.",
                        ayah.SurahNumber, ayah.AyahNumber);
                    skipped++;
                    continue;
                }

                // Multilingual + tafsir: many ayahs are uninterpretable without the tafsir
                // (unnamed prophets, pronouns resolving to prior/next ayahs). Including it in
                // the ayah's own vector lets questions about meaning retrieve correctly.
                var content = $"Surah {ayah.SurahName} ({ayah.SurahNumber}), verse {ayah.AyahNumber}. "
                    + $"Arabic: {ayah.Arabic}. "
                    + $"English: {ayah.Text}. "
                    + $"Urdu: {ayah.Urdu}. "
                    + $"Tafsir: {ayah.Tafsir}.";
                total += await EmbedAndBatchAsync(content, sourceType, ayah.Id, batch, db, cancellationToken)
                    .ConfigureAwait(false);
            }

            lastId = page[^1].Id;

            if (total > 0 && total % 500 == 0)
                _logger.LogInformation("  {Total} ayahs embedded... [{Elapsed}]", total, _sw.Elapsed);

            if (page.Count < PageSize) break;
        }

        await FlushBatchAsync(batch, db, cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("  Ayah ingestion complete: {Total} embedded, {Skipped} skipped.", total, skipped);
    }

    // ---------------------------------------------------------------
    // Hadith ingestion
    // ---------------------------------------------------------------
    private async Task IngestHadithsAsync(CancellationToken cancellationToken)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var sourceType = EmbeddingSourceType.Hadith.ToString();

        var batch = new List<Embedding>(BatchSize);
        int total = 0;
        int skipped = 0;
        long lastId = 0;

        while (true)
        {
            var page = await db.Hadiths
                .Where(h => h.Id > lastId && h.Book.Hadithscount > 0)
                .OrderBy(h => h.Id)
                .Take(PageSize)
                .Select(h => new
                {
                    h.Id,
                    ChapterTitle = h.Chapter.Titleenglish,
                    TextEnglish = h.Textenglish,
                    TextUrdu = h.Texturdu,
                    TextArabic = h.Textarabic
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            if (page.Count == 0) break;

            // Per-page existence check — stays O(PageSize) in memory forever.
            var pageIds = page.Select(p => (long)p.Id).ToList();
            var alreadyEmbedded = await db.Embeddings
                .Where(e => e.Sourcetype == sourceType && pageIds.Contains(e.Sourceid))
                .Select(e => e.Sourceid)
                .ToHashSetAsync(cancellationToken)
                .ConfigureAwait(false);

            foreach (var hadith in page)
            {
                if (alreadyEmbedded.Contains(hadith.Id)) { skipped++; continue; }

                // Embed all available languages in ONE passage so a single hadith vector
                // matches a query in any language. English drives the chain-reference guard.
                var english = hadith.TextEnglish?.Trim() ?? string.Empty;
                if (english.Length == 0)
                {
                    _logger.LogWarning("Hadith Id {Id} has no English text, skipping.", hadith.Id);
                    skipped++;
                    continue;
                }

                // Skip chain-reference hadiths ("A similar hadith has been narrated by…")
                // entirely — they carry no content and only pollute the vector search
                // with near-duplicate chunks that steal top-K slots at query time.
                if (IslamCopilot.AI.Utilities.ChainReference.IsOnly(english))
                {
                    skipped++;
                    continue;
                }

                string[] passages =
                [
                    english,
                    hadith.TextUrdu?.Trim() ?? string.Empty,
                    hadith.TextArabic?.Trim() ?? string.Empty
                ];
                var text = string.Join("\n", passages.Where(p => p.Length > 0));

                var content = string.IsNullOrWhiteSpace(hadith.ChapterTitle)
                    ? text
                    : $"Chapter: {hadith.ChapterTitle}.\n{text}";

                total += await EmbedAndBatchAsync(content, sourceType, hadith.Id, batch, db, cancellationToken)
                    .ConfigureAwait(false);
            }

            lastId = page[^1].Id;

            if (total > 0 && total % 500 == 0)
                _logger.LogInformation("  {Total} hadiths embedded... [{Elapsed}]", total, _sw.Elapsed);

            if (page.Count < PageSize) break;
        }

        await FlushBatchAsync(batch, db, cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("  Hadith ingestion complete: {Total} embedded, {Skipped} skipped.", total, skipped);
    }

    // ---------------------------------------------------------------
    // Surah alias ingestion — one embedding per alias
    // ---------------------------------------------------------------
    private async Task IngestSurahAliasesAsync(CancellationToken cancellationToken)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var sourceType = EmbeddingSourceType.Surah.ToString();

        var surahs = await db.Surahs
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

        // Batch the existence check: one query for the whole pass instead of one per alias.
        var existingBySource = (await db.Embeddings
                .AsNoTracking()
                .Where(e => e.Sourcetype == sourceType)
                .Select(e => new { e.Sourceid, e.Content })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false))
            .GroupBy(x => x.Sourceid)
            .ToDictionary(
                g => g.Key,
                g => new HashSet<string>(g.Select(x => x.Content), StringComparer.OrdinalIgnoreCase));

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
                if (existingBySource.TryGetValue(surah.Id, out var existing) && existing.Contains(alias))
                {
                    skipped++;
                    continue;
                }

                total += await EmbedAndBatchAsync(
                    alias,
                    sourceType,
                    surah.Id,
                    batch,
                    db,
                    cancellationToken).ConfigureAwait(false);
            }
        }

        await FlushBatchAsync(batch, db, cancellationToken).ConfigureAwait(false);

        _logger.LogInformation("  Surah alias ingestion complete: {Total} embedded, {Skipped} skipped.", total, skipped);
    }

    // ---------------------------------------------------------------
    // HadithBook alias ingestion — one embedding per alias
    // ---------------------------------------------------------------
    private async Task IngestHadithBookAliasesAsync(CancellationToken cancellationToken)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var sourceType = EmbeddingSourceType.HadithBook.ToString();

        var books = await db.Hadithbooks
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

        // Batch the existence check: one query for the whole pass instead of one per alias.
        var existingBySource = (await db.Embeddings
                .AsNoTracking()
                .Where(e => e.Sourcetype == sourceType)
                .Select(e => new { e.Sourceid, e.Content })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false))
            .GroupBy(x => x.Sourceid)
            .ToDictionary(
                g => g.Key,
                g => new HashSet<string>(g.Select(x => x.Content), StringComparer.OrdinalIgnoreCase));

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
                if (existingBySource.TryGetValue(book.Id, out var existing) && existing.Contains(alias))
                {
                    skipped++;
                    continue;
                }

                total += await EmbedAndBatchAsync(
                    alias,
                    sourceType,
                    book.Id,
                    batch,
                    db,
                    cancellationToken).ConfigureAwait(false);
            }
        }

        await FlushBatchAsync(batch, db, cancellationToken).ConfigureAwait(false);

        _logger.LogInformation("  HadithBook alias ingestion complete: {Total} embedded, {Skipped} skipped.", total, skipped);
    }

    // ---------------------------------------------------------------
    // HadithChapter title ingestion
    // ---------------------------------------------------------------
    private async Task IngestHadithChaptersAsync(CancellationToken cancellationToken)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var sourceType = EmbeddingSourceType.HadithChapter.ToString();

        var batch = new List<Embedding>(BatchSize);
        int total = 0;
        int skipped = 0;
        long lastId = 0;

        while (true)
        {
            var page = await db.Hadithchapters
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
            var alreadyEmbedded = await db.Embeddings
                .Where(e => e.Sourcetype == sourceType && pageIds.Contains(e.Sourceid))
                .Select(e => e.Sourceid)
                .ToHashSetAsync(cancellationToken)
                .ConfigureAwait(false);

            foreach (var chapter in page)
            {
                if (alreadyEmbedded.Contains(chapter.Id)) { skipped++; continue; }

                if (string.IsNullOrWhiteSpace(chapter.TitleEnglish))
                {
                    _logger.LogWarning("Chapter Id {Id} has no English title, skipping.", chapter.Id);
                    skipped++;
                    continue;
                }

                // Compact alias doc — book name gives context so "Prayer" in Bukhari
                // and "Prayer" in Muslim embed with slightly different neighbourhood.
                var content = $"{chapter.BookName}, chapter: {chapter.TitleEnglish}.";
                if (!string.IsNullOrWhiteSpace(chapter.TitleArabic))
                    content += $" Arabic: {chapter.TitleArabic}.";

                total += await EmbedAndBatchAsync(content, sourceType, chapter.Id, batch, db, cancellationToken)
                    .ConfigureAwait(false);
            }

            lastId = page[^1].Id;

            if (page.Count < PageSize) break;
        }

        await FlushBatchAsync(batch, db, cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("  HadithChapter ingestion complete: {Total} embedded, {Skipped} skipped.", total, skipped);
    }

    // ---------------------------------------------------------------
    // Tafsir ingestion — one embedding per tafsir entry (per ayah + language)
    // ---------------------------------------------------------------
    private async Task IngestTafsirsAsync(CancellationToken cancellationToken)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var sourceType = EmbeddingSourceType.Tafsir.ToString();

        var batch = new List<Embedding>(BatchSize);
        int total = 0;
        int skipped = 0;
        long lastId = 0;

        while (true)
        {
            var page = await (
                from t in db.Tafsirs
                join a in db.Ayahs on t.Ayahid equals a.Id
                join s in db.Surahs on a.Surahid equals s.Id
                where t.Id > lastId
                orderby t.Id
                select new
                {
                    t.Id,
                    SurahNumber = s.Number,
                    AyahNumber = a.Ayahnumber,
                    t.Language,
                    Text = t.Text
                })
                .Take(PageSize)
                .AsNoTracking()
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            if (page.Count == 0) break;

            var pageIds = page.Select(p => (long)p.Id).ToList();
            var alreadyEmbedded = await db.Embeddings
                .Where(e => e.Sourcetype == sourceType && pageIds.Contains(e.Sourceid))
                .Select(e => e.Sourceid)
                .ToHashSetAsync(cancellationToken)
                .ConfigureAwait(false);

            foreach (var tafsir in page)
            {
                if (alreadyEmbedded.Contains(tafsir.Id)) { skipped++; continue; }
                if (string.IsNullOrWhiteSpace(tafsir.Text))
                {
                    skipped++;
                    continue;
                }

                var content = $"Tafsir of Surah {tafsir.SurahNumber}, Ayah {tafsir.AyahNumber} ({tafsir.Language}): {tafsir.Text}";
                total += await EmbedAndBatchAsync(content, sourceType, tafsir.Id, batch, db, cancellationToken)
                    .ConfigureAwait(false);
            }

            lastId = page[^1].Id;
            if (page.Count < PageSize) break;
        }

        await FlushBatchAsync(batch, db, cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("  Tafsir ingestion complete: {Total} embedded, {Skipped} skipped.", total, skipped);
    }

    // ---------------------------------------------------------------
    // Scholar ingestion — one embedding per hadith-book writer (compiler),
    // so "hadiths collected by Imam Muslim" resolves to the book.
    // ---------------------------------------------------------------
    private async Task IngestScholarsAsync(CancellationToken cancellationToken)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var sourceType = EmbeddingSourceType.Scholar.ToString();

        var batch = new List<Embedding>(BatchSize);
        int total = 0;
        int skipped = 0;
        long lastId = 0;

        while (true)
        {
            var page = await db.Hadithbooks
                .Where(b => b.Id > lastId && !string.IsNullOrWhiteSpace(b.Writername))
                .OrderBy(b => b.Id)
                .Take(PageSize)
                .Select(b => new { b.Id, Writer = b.Writername })
                .AsNoTracking()
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            if (page.Count == 0) break;

            var pageIds = page.Select(p => (long)p.Id).ToList();
            var alreadyEmbedded = await db.Embeddings
                .Where(e => e.Sourcetype == sourceType && pageIds.Contains(e.Sourceid))
                .Select(e => e.Sourceid)
                .ToHashSetAsync(cancellationToken)
                .ConfigureAwait(false);

            foreach (var book in page)
            {
                if (alreadyEmbedded.Contains(book.Id)) { skipped++; continue; }

                var content = $"Scholar: {book.Writer}.";
                total += await EmbedAndBatchAsync(content, sourceType, book.Id, batch, db, cancellationToken)
                    .ConfigureAwait(false);
            }

            lastId = page[^1].Id;
            if (page.Count < PageSize) break;
        }

        await FlushBatchAsync(batch, db, cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("  Scholar ingestion complete: {Total} embedded, {Skipped} skipped.", total, skipped);
    }

    // ---------------------------------------------------------------
    // Shared core: chunk → embed → add to batch → flush if full.
    // Returns the number of rows added this call.
    // ---------------------------------------------------------------
    private async Task<int> EmbedAndBatchAsync(
        string content,
        string sourceType,
        long sourceId,
        List<Embedding> batch,
        IslamCopilot.Server.Data.Data.IslamCopilotDbContext db,
        CancellationToken cancellationToken)
    {
        var chunks = TextChunker.Chunk(content);
        int added = 0;

        foreach (var chunk in chunks)
        {
            float[] vector;
            try
            {
                vector = await _embeddingGenerator.EmbedPassageAsync(chunk, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                // A single bad chunk must never abort the whole corpus build — skip it and
                // surface the API's real reason (the exception detail carries it).
                _logger.LogWarning(ex,
                    "Embedding failed for {SourceType} source {SourceId}; chunk ({Len} chars): {Head}",
                    sourceType, sourceId, chunk.Length,
                    chunk.Length > 120 ? chunk[..120] : chunk);
                continue;
            }

            batch.Add(new Embedding
            {
                Sourceid = sourceId,
                Sourcetype = sourceType,
                Model = _embeddingGenerator.Model!,
                Content = chunk,
                Vector = new Vector(vector),
                Createdat = DateTime.UtcNow
            });
            added++;

            if (batch.Count >= BatchSize)
            {
                await FlushBatchAsync(batch, db, cancellationToken).ConfigureAwait(false);
            }
        }

        // Count only chunks added this call. Every added chunk is persisted exactly once —
        // either by an in-call flush here or by the caller's final FlushBatchAsync after the
        // loop — so summing these returns equals the total rows persisted. The old
        // "flushed + batch.Count" double-counted: batch.Count at return includes leftovers
        // from earlier calls that were already counted when they were added.
        return added;
    }

    // ---------------------------------------------------------------
    // Persists current batch and clears the EF change tracker so
    // float[4096] vectors are released from memory immediately.
    // Without ChangeTracker.Clear(), EF holds every flushed Embedding
    // as 'Unchanged' in memory for the lifetime of the DbContext —
    // across 40K hadiths that's ~640MB of vectors that never get GC'd.
    // ---------------------------------------------------------------
    private static async Task FlushBatchAsync(
        List<Embedding> batch,
        IslamCopilot.Server.Data.Data.IslamCopilotDbContext db,
        CancellationToken cancellationToken)
    {
        if (batch.Count == 0) return;
        await db.Embeddings.AddRangeAsync(batch, cancellationToken).ConfigureAwait(false);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        db.ChangeTracker.Clear();
        batch.Clear();
    }

    // ---------------------------------------------------------------
    // Cleanup: remove embeddings whose source hadith is only a
    // chain-reference ("A similar hadith has been narrated by…")
    // These pollute vector search results with useless entries.
    // ---------------------------------------------------------------
    public async Task CleanupChainReferenceEmbeddingsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        _sw.Restart();
        _logger.LogInformation("Cleaning up chain-reference embeddings...");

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

        // Find hadith IDs whose English text is purely chain-reference. Mirror the runtime
        // guard in Planner.HydrateTopResults: a long text (translation.Length > 120) is real
        // content even if it happens to contain a chain phrase like "was narrated from", so
        // only short texts are treated as pure cross-references.
        var chainRefHadithIds = await db.Hadiths
            .Where(h => h.Textenglish != null
                && h.Textenglish.Length <= 120
                && chainPatterns.Any(p => h.Textenglish.Contains(p)))
            .Select(h => h.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        _logger.LogInformation("  Found {Count} hadiths with chain-reference translations.", chainRefHadithIds.Count);

        if (chainRefHadithIds.Count == 0)
        {
            _sw.Stop();
            _logger.LogInformation("  Nothing to clean up.");
            return;
        }

        // Find embeddings that reference those hadith IDs
        var embeddingsToDelete = await db.Embeddings
            .Where(e => e.Sourcetype == hadithSource && chainRefHadithIds.Contains(e.Sourceid))
            .Select(e => e.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        _logger.LogInformation("  Found {Count} embeddings to delete.", embeddingsToDelete.Count);

        if (embeddingsToDelete.Count == 0)
        {
            _sw.Stop();
            _logger.LogInformation("  No matching embeddings found.");
            return;
        }

        // Batch delete (EF Core doesn't support bulk delete efficiently,
        // so we chunk it)
        const int batchSize = 1000;
        for (int i = 0; i < embeddingsToDelete.Count; i += batchSize)
        {
            var batch = embeddingsToDelete.Skip(i).Take(batchSize).ToList();
            await db.Embeddings
                .Where(e => batch.Contains(e.Id))
                .ExecuteDeleteAsync(cancellationToken)
                .ConfigureAwait(false);

            _logger.LogInformation("  Deleted batch {BatchNumber} ({Count} embeddings)...",
                i / batchSize + 1, batch.Count);
        }

        _sw.Stop();
        _logger.LogInformation("Chain-reference cleanup complete: {Count} embeddings deleted in {Elapsed}",
            embeddingsToDelete.Count, _sw.Elapsed);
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
