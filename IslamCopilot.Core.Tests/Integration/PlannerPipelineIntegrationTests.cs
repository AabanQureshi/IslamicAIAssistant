using IslamCopilot.AI.Builder;
using IslamCopilot.AI.ChatClients;
using IslamCopilot.AI.Configuration;
using IslamCopilot.Server.Data.Data;
using IslamCopilot.AI.Models;
using IslamCopilot.Server.Data.EF;
using IslamCopilot.AI.Models.Enums;
using IslamCopilot.AI.Planner;
using IslamCopilot.AI.Planner.Strategies;
using IslamCopilot.AI.Retrieval;
using PlannerType = IslamCopilot.AI.Planner.Planner;

namespace IslamCopilot.AI.Tests.Integration;

/// <summary>
/// Full ExplainAyah path through the real <see cref="Planner"/> against a scratch
/// database. This covers the whole wiring the unit tests can only inspect piecewise:
/// estimate (FixedOne, no DB) -> Direct strategy -> repository fetch + hydrate ->
/// ContextBuilder assembly, plus the status preamble emitted after the estimate.
/// The 20/21-result rerank boundary is NOT exercised here: it needs a live vector
/// index AND the live NVIDIA rerank endpoint, and RerankingService is non-virtual.
/// </summary>
public class PlannerPipelineIntegrationTests
{
    [Fact]
    [Trait("Category", "Integration")]
    public async Task ExplainAyah_ReturnsDirectStrategy_AyahText_AndStatusMessage()
    {
        await using var db = await IntegrationTestDatabase.CreateAsync();
        if (db is null) return; // DB unreachable -> skip

        await SeedAyahAsync(db);

        var contextBuilder = new ContextBuilder();
        var repository = new Repository(db.CreateFactory());
        var retrieval = new RetrievalService(
            db.CreateFactory(),
            new EmbeddingGenerator(new AIConfig { ApiKey = "unused", BaseUrl = "http://localhost", EmbeddingModel = "unused" }));
        var reranker = new RerankingService(
            new AIConfig { ApiKey = "unused", BaseUrl = "http://localhost", RerankModel = "unused" },
            Microsoft.Extensions.Logging.Abstractions.NullLogger<RerankingService>.Instance);
        var aliasCache = new AliasCache();
        var estimator = new ResourceEstimator(repository, retrieval, aliasCache);
        var strategies = new Dictionary<ProcessingStrategy, IProcessingStrategy>
        {
            [ProcessingStrategy.Direct] = new DirectStrategy(contextBuilder),
            [ProcessingStrategy.Ranked] = new RankedStrategy(contextBuilder),
            [ProcessingStrategy.Categorized] = new CategorizedStrategy(),
            [ProcessingStrategy.Structured] = new StructuredStrategy(),
        };
        var planner = new PlannerType(
            repository, contextBuilder, retrieval, reranker,
            estimator, new StrategySelector(), strategies, aliasCache,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<PlannerType>.Instance);

        var qr = new QueryUnderstandingResult
        {
            Intent = QueryIntent.Reference,
            Operation = QueryOperation.ExplainAyah,
            Language = QueryLanguage.English,
            Retrieval = new RetrievalInfo { OriginalQuery = "Explain Ayatul Kursi", ElaboratedQuery = "ayatul kursi" },
            Entities = new QueryEntities { Surah = 1, Ayah = 1 }
        };

        var plan = await planner.ExecutePlanAsync(qr, CancellationToken.None);

        Assert.Equal("Direct", plan.Telemetry.StrategyName);
        Assert.Equal("Looking up Ayah 1 of Surah 1…", plan.StatusMessage);
        Assert.Contains("Ayah Number  : 1", plan.Context);
        Assert.Contains("Translation of ayah 1", plan.Context);
        Assert.Contains("Original Query   : Explain Ayatul Kursi", plan.Context);
    }

    // ── Helpers ────────────────────────────────────────────────

    private static async Task SeedAyahAsync(IntegrationTestDatabase db)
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
            Totalayahs = 7,
            Revelationorder = 5,
            Rukus = 1,
            Startindex = 0
        });
        ctx.Ayahs.Add(new Ayah
        {
            Id = 1,
            Surahid = 1,
            Ayahnumber = 1,
            Textarabic = "بِسْمِ اللَّهِ الرَّحْمَٰنِ الرَّحِيمِ",
            Juznumber = 1,
            Hizbquarter = 1,
            Manzil = 1,
            Rukunumber = 1,
            Sajda = false
        });
        ctx.Translations.Add(new Translation
        {
            Id = 1,
            Ayahid = 1,
            Language = "en",
            Text = "Translation of ayah 1"
        });

        await ctx.SaveChangesAsync();
    }
}
