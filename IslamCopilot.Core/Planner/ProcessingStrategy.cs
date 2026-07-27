namespace IslamCopilot.Core.Planner;

/// <summary>
/// Determines how the pipeline assembles context from retrieved results.
/// Selected by StrategySelector based on ResourceEstimate count.
/// </summary>
public enum ProcessingStrategy
{
    /// <summary>1-30 results: pass all directly to context builder (current behavior).</summary>
    Direct,

    /// <summary>30-100 results: apply MMR diversity filter, then pass top-N.</summary>
    Ranked,

    /// <summary>100-1000 results: group by category (surah/book/chapter), show summaries.</summary>
    Categorized,

    /// <summary>1000+ results: show aggregate stats + guide the LLM to narrow.</summary>
    Structured
}
