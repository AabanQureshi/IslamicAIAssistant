namespace IslamCopilot.Core.Planner;

/// <summary>
/// What kind of operation produced this estimate.
/// </summary>
public enum EstimateSource
{
    /// <summary>Count came from a direct SQL COUNT query (exact).</summary>
    DatabaseCount,

    /// <summary>Count came from a vector search probe with threshold.</summary>
    VectorProbe,

    /// <summary>Fixed — entity-based operations always return a small known set.</summary>
    Fixed
}

/// <summary>
/// Lightweight count-based estimate of how many results this query will produce.
/// Obtained by COUNT queries or a vector probe — no full result materialization.
/// </summary>
public sealed class ResourceEstimate
{
    /// <summary>Estimated number of content rows (ayahs, hadiths, embeddings).</summary>
    public int EstimatedCount { get; init; }

    /// <summary>True if the estimate was obtained via COUNT SQL query (exact, not estimated).</summary>
    public bool IsExact { get; init; }

    /// <summary>What category of operation produced this estimate.</summary>
    public EstimateSource Source { get; init; }

    /// <summary>
    /// Human-readable label describing what's being searched.
    /// Used in the status preamble shown to the user (e.g. "hadiths", "Quran verses").
    /// </summary>
    public string SourceLabel { get; init; } = "results";
}
