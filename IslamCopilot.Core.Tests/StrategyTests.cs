using IslamCopilot.AI.Builder;
using IslamCopilot.AI.Models.DTOs;
using IslamCopilot.AI.Planner.Strategies;

namespace IslamCopilot.AI.Tests;

public class StrategyTests
{
    private static List<IKnowledgeContent> BuildAyahs(int surah, int count)
    {
        return Enumerable.Range(1, count)
            .Select(n => new AyahContent
            {
                SourceId = n,
                SurahNumber = surah,
                SurahName = "Al-Baqarah",
                AyahNumber = n,
                Arabic = $"الآية {n}",
                Translation = $"Translation of ayah {n}",
                TranslationLanguage = "en"
            })
            .Cast<IKnowledgeContent>()
            .ToList();
    }

    // ── StructuredStrategy ─────────────────────────────────────

    [Fact]
    public void StructuredStrategy_For1500Total_ShowsBoundedEvidenceAndAggregate()
    {
        var strategy = new StructuredStrategy();
        var result = new RetrievalResult
        {
            Contents = BuildAyahs(surah: 2, count: 20),
            TotalCount = 1500
        };

        var ctx = strategy.AssembleContext("original", "elaborated", result);

        // Aggregate stats present.
        Assert.Contains("Total matches: ~1500", ctx);
        Assert.Contains("Breakdown by Source", ctx);

        // Top-surah grouping present.
        Assert.Contains("Top Surahs with Matches", ctx);
        Assert.Contains("2. Al-Baqarah (20 verses)", ctx);

        // Broad queries still need real scriptural evidence, but only the first 10 are rendered.
        Assert.Contains("Translation of ayah 1", ctx);
        Assert.Contains("Translation of ayah 10", ctx);
        Assert.DoesNotContain("Translation of ayah 11", ctx);
        Assert.DoesNotContain("--- Result 11 ---", ctx);
        Assert.Equal(result.Contents.Take(10), strategy.UsedContents(result));
    }

    [Fact]
    public void StructuredStrategy_TopSurahGrouping_OrdersByCountDescending()
    {
        var strategy = new StructuredStrategy();
        var contents = BuildAyahs(surah: 2, count: 15)
            .Concat(BuildAyahs(surah: 3, count: 5))
            .ToList();
        var result = new RetrievalResult { Contents = contents, TotalCount = 20 };

        var ctx = strategy.AssembleContext("original", "elaborated", result);

        // Surah 2 (15 verses) must be listed before Surah 3 (5 verses).
        int idx2 = ctx.IndexOf("2. Al-Baqarah (15 verses)", StringComparison.Ordinal);
        int idx3 = ctx.IndexOf("3. Al-Baqarah (5 verses)", StringComparison.Ordinal);
        Assert.True(idx2 >= 0 && idx3 >= 0 && idx2 < idx3,
            "Higher-count surah should be listed first.");
    }

    // ── CategorizedStrategy ────────────────────────────────────

    [Fact]
    public void CategorizedStrategy_For25Ayahs_ShowsTop10InFull_AndGroupsRemainder()
    {
        var strategy = new CategorizedStrategy();
        var result = new RetrievalResult
        {
            Contents = BuildAyahs(surah: 2, count: 25),
            TotalCount = 25
        };

        var ctx = strategy.AssembleContext("original", "elaborated", result);

        Assert.Contains("Showing the 10 most relevant results in full below.", ctx);
        Assert.Contains("--- Result 1 ---", ctx);          // top 10 shown in full
        Assert.Contains("Source: Quran — Surah 2 (Al-Baqarah), Ayah 1", ctx);
        Assert.Contains("Additional Results (15 more)", ctx);
        Assert.Contains("by Surah:", ctx);
        Assert.Contains("Surah 2 (Al-Baqarah): 15 more verses", ctx);
    }

    [Fact]
    public void CategorizedStrategy_Under10Results_ShowsAllInFull_NoGrouping()
    {
        var strategy = new CategorizedStrategy();
        var result = new RetrievalResult
        {
            Contents = BuildAyahs(surah: 2, count: 5),
            TotalCount = 5
        };

        var ctx = strategy.AssembleContext("original", "elaborated", result);

        Assert.Contains("Showing the 10 most relevant results in full below.", ctx);
        Assert.DoesNotContain("Additional Results", ctx);
    }

    // ── DirectStrategy ─────────────────────────────────────────

    [Fact]
    public void DirectStrategy_RendersAyahTextThroughContextBuilder()
    {
        var strategy = new DirectStrategy(new ContextBuilder());
        var ayah = new AyahContent
        {
            SourceId = 1,
            SurahNumber = 2,
            SurahName = "Al-Baqarah",
            AyahNumber = 255,
            Arabic = "اللَّهُ لَا إِلَٰهَ إِلَّا هُوَ",
            Translation = "Allah - there is no deity except Him",
            TranslationLanguage = "en"
        };
        var result = new RetrievalResult { Contents = [ayah] };

        var ctx = strategy.AssembleContext("Ayatul Kursi", "ayatul kursi", result);

        Assert.Contains("Ayah Number  : 255", ctx);
        Assert.Contains("Surah Name   : Al-Baqarah", ctx);
        Assert.Contains("Allah - there is no deity except Him", ctx);
        Assert.Contains("Original Query   : Ayatul Kursi", ctx);
    }
}
