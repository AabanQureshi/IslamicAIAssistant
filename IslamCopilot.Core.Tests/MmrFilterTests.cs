using IslamCopilot.AI.Models.DTOs;
using IslamCopilot.AI.Retrieval;

namespace IslamCopilot.AI.Tests;

public class MmrFilterTests
{
    private static EmbeddingRetrievalContent Item(long id, string content, double score) => new()
    {
        SourceId = id,
        Content = content,
        Score = score
    };

    [Fact]
    public void Apply_ObservableDiversity_DissimilarItemSelectedOverNearDuplicate()
    {
        // item0 and item1 are near-duplicates; item2 is dissimilar.
        // item0 carries the top score so it is always selected first; item1 and
        // item2 are equally relevant, so MMR's diversity term must pick item2.
        var items = new List<IKnowledgeContent>
        {
            Item(1, "the prophet taught patience and faith in god", 0.95),
            Item(2, "the prophet taught patience and faith in god almighty", 0.90),
            Item(3, "charity zakat poor wealth giving alms", 0.90)
        };

        var selected = MmrFilter.Apply(items, maxResults: 2);

        Assert.Equal(2, selected.Count);
        Assert.Equal(1L, ((EmbeddingRetrievalContent)selected[0]).SourceId);
        Assert.Equal(3L, ((EmbeddingRetrievalContent)selected[1]).SourceId); // dissimilar, not the near-duplicate (2)
    }

    [Fact]
    public void Apply_WhenResultCountEqualsMaxResults_PassesThroughUnchanged()
    {
        var items = new List<IKnowledgeContent>
        {
            Item(1, "one", 0.9),
            Item(2, "two", 0.8)
        };

        var selected = MmrFilter.Apply(items, maxResults: 2);

        Assert.Same(items, selected);        // same list instance, not a copy
        Assert.Equal(2, selected.Count);
        Assert.Equal(1L, ((EmbeddingRetrievalContent)selected[0]).SourceId);
        Assert.Equal(2L, ((EmbeddingRetrievalContent)selected[1]).SourceId);
    }

    [Fact]
    public void Apply_MaxResultsLargerThanResultCount_ReturnsAll()
    {
        var items = new List<IKnowledgeContent>
        {
            Item(1, "one", 0.9),
            Item(2, "two", 0.8)
        };

        var selected = MmrFilter.Apply(items, maxResults: 10);

        Assert.Same(items, selected);
        Assert.Equal(2, selected.Count);
    }
}
