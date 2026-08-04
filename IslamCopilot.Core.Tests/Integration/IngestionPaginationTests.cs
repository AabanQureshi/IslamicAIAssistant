using IslamCopilot.AI.ChatClients;
using IslamCopilot.AI.Configuration;
using IslamCopilot.AI.Ingestion;
using IslamCopilot.Server.Data.EF;
using IslamCopilot.AI.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace IslamCopilot.AI.Tests.Integration;

/// <summary>
/// Keyset-pagination ingestion over a scratch database. The ingestion loop reads
/// pages of <c>PageSize</c> rows ordered by Id and must (a) embed every row once,
/// (b) be idempotent on re-run, and (c) terminate cleanly when the row count is an
/// exact multiple of the page size. Requires a reachable PG server (ISLAMICDB_CONN)
/// and a reachable embedding endpoint; skipped (early-return) otherwise.
/// </summary>
public class IngestionPaginationTests
{
    private const string SourceType = "Ayah";

    [Fact]
    [Trait("Category", "Integration")]
    public async Task KeysetPagination_Seeds120_ReRunAddsZero()
    {
        await using var db = await IntegrationTestDatabase.CreateAsync();
        if (db is null) return; // DB unreachable -> skip
        var config = EmbeddingConfigFromEnv();
        if (string.IsNullOrWhiteSpace(config.ApiKey)) return; // no embedding endpoint -> skip

        await SeedAyahsAsync(db, count: 120);

        var service = new IngestionService(db.CreateFactory(), new EmbeddingGenerator(config), Microsoft.Extensions.Logging.Abstractions.NullLogger<IngestionService>.Instance);
        await service.RunAsync([EmbeddingSourceType.Ayah], CancellationToken.None);

        Assert.Equal(120, await CountEmbeddingsAsync(db));

        // Second pass: keyset pagination must skip every already-embedded row.
        await service.RunAsync([EmbeddingSourceType.Ayah], CancellationToken.None);

        Assert.Equal(120, await CountEmbeddingsAsync(db));
    }

    [Fact]
    [Trait("Category", "Integration")]
    public async Task KeysetPagination_ExactPageSizeMultiple_TerminatesWithoutMissingRows()
    {
        await using var db = await IntegrationTestDatabase.CreateAsync();
        if (db is null) return; // DB unreachable -> skip
        var config = EmbeddingConfigFromEnv();
        if (string.IsNullOrWhiteSpace(config.ApiKey)) return; // no embedding endpoint -> skip

        // PageSize is 50; exactly 100 rows is a clean 2-page multiple that must
        // not skip the final page and must not loop forever on an empty third page.
        await SeedAyahsAsync(db, count: 100);

        var service = new IngestionService(db.CreateFactory(), new EmbeddingGenerator(config), Microsoft.Extensions.Logging.Abstractions.NullLogger<IngestionService>.Instance);
        await service.RunAsync([EmbeddingSourceType.Ayah], CancellationToken.None);

        Assert.Equal(100, await CountEmbeddingsAsync(db));
    }

    // ── Helpers ────────────────────────────────────────────────

    private static AIConfig EmbeddingConfigFromEnv()
    {
        var key = Environment.GetEnvironmentVariable("NVIDIA__ApiKey")
                  ?? Environment.GetEnvironmentVariable("NvidiaAI__ApiKey");
        return new AIConfig
        {
            ApiKey = key ?? string.Empty,
            BaseUrl = "https://integrate.api.nvidia.com/v1",
            EmbeddingModel = "nv-embed-v1"
        };
    }

    private static async Task SeedAyahsAsync(IntegrationTestDatabase db, int count)
    {
        await using var ctx = db.CreateFactory().CreateDbContext();

        ctx.Surahs.Add(new Surah
        {
            Id = 1,
            Number = 1,
            Namearabic = "الفاتحة",
            Nametransliteration = "Al-Fatihah",
            Nameenglish = "Al-Fatihah",
            Revelationtype = "Meccan",
            Totalayahs = count,
            Revelationorder = 5,
            Rukus = 1,
            Startindex = 0
        });

        for (int i = 1; i <= count; i++)
        {
            ctx.Ayahs.Add(new Ayah
            {
                Id = i,
                Surahid = 1,
                Ayahnumber = i,
                Textarabic = $"الآية {i}",
                Juznumber = 1,
                Hizbquarter = 1,
                Manzil = 1,
                Rukunumber = 1,
                Sajda = false
            });
            ctx.Translations.Add(new Translation
            {
                Id = i,
                Ayahid = i,
                Language = "en",
                Text = $"Translation of ayah {i}"
            });
        }

        await ctx.SaveChangesAsync();
    }

    private static async Task<int> CountEmbeddingsAsync(IntegrationTestDatabase db)
    {
        await using var ctx = db.CreateFactory().CreateDbContext();
        return await ctx.Embeddings.CountAsync(e => e.Sourcetype == SourceType);
    }
}
