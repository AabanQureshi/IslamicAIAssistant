using IslamCopilot.AI.Models;
using IslamCopilot.AI.Models.DTOs;

namespace IslamCopilot.AI.Planner;

public sealed record PlanExecutionResult(
    string Context,
    PipelineSnapshot Telemetry,
    string? StatusMessage,
    RetrievalResult Retrieval,
    IReadOnlyList<IKnowledgeContent> UsedContents);

public interface IPlanner
{
    /// <summary>
    /// Execute the 4-phase pipeline: Estimate → Select Strategy → Execute → Assemble.
    /// </summary>
    Task<PlanExecutionResult> ExecutePlanAsync(
        QueryUnderstandingResult qr,
        CancellationToken cancellationToken);
}
