using IslamCopilot.Core.Models.DTOs;

namespace IslamCopilot.Core.Planner.Strategies;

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
}
