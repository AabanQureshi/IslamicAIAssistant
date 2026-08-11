using IslamCopilot.AI.Models.DTOs;

namespace IslamCopilot.AI.Planner.Strategies;

/// <summary>
/// Each strategy takes the raw retrieval result and produces
/// an assembled context string appropriate for the volume of data.
/// </summary>
public interface IProcessingStrategy
{
    /// <summary>Which strategy this is.</summary>
    ProcessingStrategy Type { get; }

    /// <summary>
    /// Assemble raw retrieval results into a context string
    /// that the ChatClient LLM can consume intelligently.
    /// </summary>
    string AssembleContext(
        string originalQuery,
        string elaboratedQuery,
        RetrievalResult rawRetrieval);

    /// <summary>
    /// The subset of <paramref name="rawRetrieval"/> that this strategy actually rendered
    /// into the context. Citations must be built from this subset, not the full retrieval —
    /// otherwise the UI can list content the model never saw.
    /// </summary>
    IEnumerable<IKnowledgeContent> UsedContents(RetrievalResult rawRetrieval);
}
