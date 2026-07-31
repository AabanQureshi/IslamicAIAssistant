using IslamCopilot.Core.Builder;
using IslamCopilot.Core.Models.DTOs;

namespace IslamCopilot.Core.Planner.Strategies;

/// <summary>
/// Direct strategy — 1-30 results.
/// Passes everything through to the existing ContextBuilder unchanged.
/// This matches current behavior exactly.
/// </summary>
public sealed class DirectStrategy : IProcessingStrategy
{
    private readonly ContextBuilder _contextBuilder;

    public ProcessingStrategy Type => ProcessingStrategy.Direct;

    public DirectStrategy(ContextBuilder contextBuilder)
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
}
