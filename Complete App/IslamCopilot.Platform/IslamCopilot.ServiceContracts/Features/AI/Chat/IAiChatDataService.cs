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

    /// <summary>
    /// Loads the persisted message thread for a session (newest-last), so the UI can
    /// restore the conversation when a user returns to the chat page.
    /// </summary>
    Task<IReadOnlyList<AiChatMessageModel>> GetSessionMessagesAsync(
        string sessionId,
        string userId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Returns the caller's chat sessions, most-recently-updated first, paginated.
    /// </summary>
    Task<IReadOnlyList<AiChatSessionSummary>> ListSessionsAsync(
        string userId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken);
}
