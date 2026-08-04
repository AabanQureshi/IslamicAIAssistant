namespace IslamCopilot.ServiceContracts.Features.AI.Chat;

public interface IAiChatDataService
{
    /// <summary>
    /// Runs the full pipeline (QUE → Planner → retrieval → streaming generation) for one
    /// chat turn and yields SSE events. Persists the conversation and debits credits.
    /// </summary>
    IAsyncEnumerable<AiChatEvent> StreamChatAsync(
        AiChatRequest request,
        string userId,
        CancellationToken cancellationToken);
}
