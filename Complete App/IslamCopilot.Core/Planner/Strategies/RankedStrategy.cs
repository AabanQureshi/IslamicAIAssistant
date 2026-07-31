using IslamCopilot.Core.Builder;
using IslamCopilot.Core.Models.DTOs;
using IslamCopilot.Core.Retrieval;

namespace IslamCopilot.Core.Planner.Strategies;

/// <summary>
/// Ranked strategy — 30-100 results.
/// Applies MMR diversity filter to eliminate near-duplicates,
/// then delegates to the existing ContextBuilder.
/// </summary>
public sealed class RankedStrategy : IProcessingStrategy
{
    private readonly ContextBuilder _contextBuilder;

    public ProcessingStrategy Type => ProcessingStrategy.Ranked;

    private const int MaxRankedResults = 25;
    private const double MmrLambda = 0.7;

    public RankedStrategy(ContextBuilder contextBuilder)
    {
        _contextBuilder = contextBuilder;
    }

    public string AssembleContext(
        string originalQuery,
        string elaboratedQuery,
        RetrievalResult rawRetrieval)
    {
        // Extract EmbeddingRetrievalContent items for MMR filtering
        var embedItems = rawRetrieval.Contents
            .OfType<EmbeddingRetrievalContent>()
            .ToList();

        if (embedItems.Count > MaxRankedResults)
        {
            var diversified = MmrFilter.Apply(embedItems, MaxRankedResults, MmrLambda);

            // Reconstruct RetrievalResult with filtered items.
            // Keep non-EmbeddingRetrievalContent items (e.g. AyahContent, HadithContent) as-is.
            var otherItems = rawRetrieval.Contents
                .Where(c => c is not EmbeddingRetrievalContent);

            var filtered = new RetrievalResult
            {
                Contents = [.. otherItems, .. diversified],
                Metadata = rawRetrieval.Metadata
            };

            return _contextBuilder.BuildContext(originalQuery, elaboratedQuery, filtered);
        }

        return _contextBuilder.BuildContext(originalQuery, elaboratedQuery, rawRetrieval);
    }
}
