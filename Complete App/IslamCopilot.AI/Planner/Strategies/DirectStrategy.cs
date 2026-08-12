using IslamCopilot.AI.Builder;
using IslamCopilot.AI.Models.DTOs;

namespace IslamCopilot.AI.Planner.Strategies;

/// <summary>
/// Direct strategy — 1-30 results.
/// Passes everything through to the existing ContextBuilder unchanged.
/// This matches current behavior exactly.
/// </summary>
public sealed class DirectStrategy : IProcessingStrategy
{
    private readonly IContextBuilder _contextBuilder;

    public ProcessingStrategy Type => ProcessingStrategy.Direct;

    public DirectStrategy(IContextBuilder contextBuilder)
    {
        _contextBuilder = contextBuilder;
    }

    public string AssembleContext(
        string originalQuery,
        string elaboratedQuery,
        RetrievalResult rawRetrieval)
    {
        return _contextBuilder.BuildContext(originalQuery, elaboratedQuery, rawRetrieval);
    }

    /// <summary>Direct passes every result through unchanged.</summary>
    public IEnumerable<IKnowledgeContent> UsedContents(RetrievalResult rawRetrieval)
        => rawRetrieval.Contents;
}
