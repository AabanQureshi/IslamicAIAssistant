using IslamCopilot.AI.Models.Enums;

namespace IslamCopilot.AI.ChatClients;

public interface IChatClient
{
    /// <summary>
    /// Streams the model's answer for the given assembled context as a sequence of
    /// text deltas. Never buffers — the caller writes each chunk to the SSE stream.
    /// </summary>
    IAsyncEnumerable<string> GenerateStreamingResponseAsync(
        string context,
        QueryOperation queryOperation,
        CancellationToken cancellationToken,
        bool hasRetrievedContent = true,
        QueryLanguage queryLanguage = QueryLanguage.Unknown);
}
