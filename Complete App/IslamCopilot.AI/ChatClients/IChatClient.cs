using IslamCopilot.AI.Models.Enums;

namespace IslamCopilot.AI.ChatClients;

public interface IChatClient
{
    /// <summary>False when the AI provider is not configured. Callers should short-circuit
    /// with a friendly state rather than running retrieval/embedding, which would throw.</summary>
    bool IsConfigured { get; }

    /// <summary>
    /// Streams the model's answer for the given assembled context as a sequence of
    /// text deltas. Never buffers — the caller writes each chunk to the SSE stream.
    /// </summary>
    /// <param name="history">Optional prior user/assistant turns (oldest first) from the
    /// session's context cache, giving the model memory of the conversation.</param>
    IAsyncEnumerable<string> GenerateStreamingResponseAsync(
        string context,
        QueryOperation queryOperation,
        CancellationToken cancellationToken,
        bool hasRetrievedContent = true,
        QueryLanguage queryLanguage = QueryLanguage.Unknown,
        IReadOnlyList<(string Role, string Content)>? history = null);
}
