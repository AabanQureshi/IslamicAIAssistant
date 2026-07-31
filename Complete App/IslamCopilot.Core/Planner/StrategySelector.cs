namespace IslamCopilot.Core.Planner;

/// <summary>
/// Phase 2 of the pipeline: selects a ProcessingStrategy
/// based on the ResourceEstimate's volume count.
/// </summary>
public sealed class StrategySelector
{
    public ProcessingStrategy Select(ResourceEstimate estimate)
    {
        int count = estimate.EstimatedCount;

        return count switch
        {
            <= 0 => ProcessingStrategy.Direct,
            <= 30 => ProcessingStrategy.Direct,
            <= 100 => ProcessingStrategy.Ranked,
            <= 1000 => ProcessingStrategy.Categorized,
            _ => ProcessingStrategy.Structured
        };
    }
}
