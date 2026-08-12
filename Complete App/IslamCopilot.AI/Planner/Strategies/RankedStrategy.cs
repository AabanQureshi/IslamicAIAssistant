using IslamCopilot.AI.Builder;
using IslamCopilot.AI.Models.DTOs;
using IslamCopilot.AI.Retrieval;

namespace IslamCopilot.AI.Planner.Strategies;

/// <summary>
/// Ranked strategy — 30-100 results.
/// Applies MMR diversity filter to the HYDRATED results (AyahContent/HadithContent —
/// never raw embedding chunks) to eliminate near-duplicates, then delegates to the
/// ContextBuilder.
/// </summary>
public sealed class RankedStrategy : IProcessingStrategy
{
    private readonly IContextBuilder _contextBuilder;

    public ProcessingStrategy Type => ProcessingStrategy.Ranked;

    private const int MaxRankedResults = 25;
    private const double MmrLambda = 0.7;

    public RankedStrategy(IContextBuilder contextBuilder)
    {
        _contextBuilder = contextBuilder;
    }

    public string AssembleContext(
        string originalQuery,
        string elaboratedQuery,
        RetrievalResult rawRetrieval)
    {
        var selected = SelectContents(rawRetrieval);

        var filtered = new RetrievalResult
        {
            Contents = selected,
            Metadata = rawRetrieval.Metadata
        };

        return _contextBuilder.BuildContext(originalQuery, elaboratedQuery, filtered);
    }

    /// <summary>The MMR-diversified subset this strategy actually renders into context.
    /// Deterministic, so recomputation here and in AssembleContext yields the same set —
    /// citations therefore match exactly what the model saw.</summary>
    public IEnumerable<IKnowledgeContent> UsedContents(RetrievalResult rawRetrieval)
        => SelectContents(rawRetrieval);

    private static IReadOnlyList<IKnowledgeContent> SelectContents(RetrievalResult rawRetrieval)
    {
        var contents = rawRetrieval.Contents.ToList();
        return contents.Count > MaxRankedResults
            ? MmrFilter.Apply(contents, MaxRankedResults, MmrLambda)
            : contents;
    }
}
