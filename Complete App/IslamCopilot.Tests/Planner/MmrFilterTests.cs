using IslamCopilot.AI.Models.DTOs;
using IslamCopilot.AI.Retrieval;
using Xunit;

namespace IslamCopilot.Tests.Planner;

public class MmrFilterTests
{
    [Fact]
    public void Apply_KeepsAllWhenAtOrBelowMax()
    {
        var items = MakeItems(3);
        var result = MmrFilter.Apply(items, 10);
        Assert.Equal(3, result.Count);
    }

    [Fact]
    public void Apply_CapsToMaxResults()
    {
        var items = MakeItems(50);
        var result = MmrFilter.Apply(items, 25);
        Assert.Equal(25, result.Count);
    }

    [Fact]
    public void Apply_KeepsTopRelevantFirst()
    {
        // Two identical items followed by a distinct one — the distinct item
        // should still be picked (diversity) but the first (most relevant) stays.
        var items = new List<IKnowledgeContent>
        {
            new AyahContent { SurahNumber = 1, AyahNumber = 1, Translation = "patience in hardship" },
            new AyahContent { SurahNumber = 1, AyahNumber = 2, Translation = "patience in hardship" },
            new AyahContent { SurahNumber = 2, AyahNumber = 255, Translation = "Allah the living sustainer" },
        };

        var result = MmrFilter.Apply(items, 3, lambda: 0.7);

        Assert.Equal(items[0], result[0]); // top-relevance anchor preserved
        Assert.Equal(3, result.Count);     // distinct item not dropped as duplicate
    }

    private static List<IKnowledgeContent> MakeItems(int count)
        => Enumerable.Range(1, count)
            .Select(i => (IKnowledgeContent)new AyahContent
            {
                SurahNumber = 1,
                AyahNumber = i,
                Translation = $"verse number {i}"
            })
            .ToList();
}
