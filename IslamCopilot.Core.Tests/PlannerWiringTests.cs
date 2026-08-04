using System.Reflection;
using IslamCopilot.AI.Models;
using IslamCopilot.AI.Models.Enums;
using IslamCopilot.AI.Planner;
using PlannerType = IslamCopilot.AI.Planner.Planner;

namespace IslamCopilot.AI.Tests;

/// <summary>
/// Planner wiring rules that are observable without a live DB:
/// strategy selection from the volume estimate and the status preamble that
/// the pipeline emits after the estimate phase.
/// </summary>
public class PlannerWiringTests
{
    // ── StrategySelector: count -> strategy ────────────────────

    [Theory]
    [InlineData(0, ProcessingStrategy.Direct)]
    [InlineData(1, ProcessingStrategy.Direct)]
    [InlineData(30, ProcessingStrategy.Direct)]
    [InlineData(31, ProcessingStrategy.Ranked)]
    [InlineData(100, ProcessingStrategy.Ranked)]
    [InlineData(101, ProcessingStrategy.Categorized)]
    [InlineData(1000, ProcessingStrategy.Categorized)]
    [InlineData(1001, ProcessingStrategy.Structured)]
    [InlineData(1500, ProcessingStrategy.Structured)]
    public void StrategySelector_MapsVolumeToStrategy(int count, ProcessingStrategy expected)
    {
        var estimate = new ResourceEstimate
        {
            EstimatedCount = count,
            IsExact = true,
            Source = EstimateSource.Fixed,
            SourceLabel = "results"
        };

        var actual = new StrategySelector().Select(estimate);

        Assert.Equal(expected, actual);
    }

    // ── BuildStatusMessage (private static, exercised via reflection) ──

    private static readonly MethodInfo BuildStatusMessage =
        typeof(PlannerType).GetMethod("BuildStatusMessage", BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new MissingMethodException(nameof(PlannerType), "BuildStatusMessage");

    private static PipelineContext Context(QueryOperation operation, QueryEntities entities, int count)
    {
        var ctx = new PipelineContext
        {
            Query = new QueryUnderstandingResult
            {
                Intent = QueryIntent.Reference,
                Operation = operation,
                Language = QueryLanguage.English,
                Retrieval = new RetrievalInfo(),
                Entities = entities
            },
            CancellationToken = CancellationToken.None
        };
        ctx.Estimate = new ResourceEstimate { EstimatedCount = count, SourceLabel = "Quran verses" };
        return ctx;
    }

    private static string? Status(PipelineContext ctx)
        => (string?)BuildStatusMessage.Invoke(null, [ctx]);

    [Fact]
    public void ExplainAyah_StatusMessage_NamesSurahAndAyah()
    {
        var ctx = Context(QueryOperation.ExplainAyah,
            new QueryEntities { Surah = 2, Ayah = 255 }, count: 1);

        Assert.Equal("Looking up Ayah 255 of Surah 2…", Status(ctx));
    }

    [Fact]
    public void ExplainSurah_StatusMessage_NamesSurah()
    {
        var ctx = Context(QueryOperation.ExplainSurah,
            new QueryEntities { Surah = 1 }, count: 114);

        Assert.Equal("Looking up Surah 1…", Status(ctx));
    }

    [Fact]
    public void ExplainHadith_WithNumber_NamesHadith()
    {
        var ctx = Context(QueryOperation.ExplainHadith,
            new QueryEntities { HadithNumber = "1" }, count: 1);

        Assert.Equal("Looking up Hadith 1…", Status(ctx));
    }

    [Fact]
    public void ExplainHadith_WithBook_SearchesBook()
    {
        var ctx = Context(QueryOperation.ExplainHadith,
            new QueryEntities { Book = "Sahih al-Bukhari" }, count: 120);

        Assert.Equal("Searching hadiths from Sahih al-Bukhari…", Status(ctx));
    }

    [Fact]
    public void SearchQuran_Over1000_AnnouncesStructuredSummary()
    {
        var ctx = Context(QueryOperation.SearchQuran, new QueryEntities(), count: 1500);

        Assert.Equal("1,500 matching Quran verses found — generating a structured summary…", Status(ctx));
    }

    [Fact]
    public void MetadataLookup_StatusMessage()
    {
        var ctx = Context(QueryOperation.MetadataLookup, new QueryEntities(), count: 1);

        Assert.Equal("Looking up metadata…", Status(ctx));
    }

    [Fact]
    public void ZeroEstimate_ProducesNoStatusMessage()
    {
        var ctx = Context(QueryOperation.Greeting, new QueryEntities(), count: 0);

        Assert.Null(Status(ctx));
    }
}
