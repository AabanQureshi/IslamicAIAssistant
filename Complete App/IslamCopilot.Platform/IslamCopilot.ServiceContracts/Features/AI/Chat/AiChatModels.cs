namespace IslamCopilot.ServiceContracts.Features.AI.Chat;

/// <summary>Request body for a streaming chat turn.</summary>
public class AiChatRequest
{
    public string Message { get; set; } = string.Empty;

    /// <summary>Existing session id, or null to start a new conversation.</summary>
    public string? SessionId { get; set; }
}

/// <summary>A citation attached to the generated answer, e.g. "Surah Al-Baqarah 2:255".</summary>
public record AiCitation(string Source, string Reference, string? Grade, string? Target = null);

/// <summary>Base event for the SSE stream.</summary>
public abstract record AiChatEvent;

/// <summary>Emitted first — session id + optional progress status from the planner.</summary>
public sealed record AiChatStatusEvent(string SessionId, string? StatusMessage, string Operation) : AiChatEvent;

/// <summary>One token delta of the generated answer.</summary>
public sealed record AiChatTokenEvent(string Text) : AiChatEvent;

/// <summary>Emitted last — credits debited and citations backing the answer.</summary>
public sealed record AiChatDoneEvent(int CreditsDebited, IReadOnlyList<AiCitation> Citations) : AiChatEvent;

/// <summary>One persisted message in a session, used to reload the chat thread on revisit.</summary>
public sealed record AiChatMessageModel(string Role, string Content, string? CitationsJson);

/// <summary>One row in the user's chat-history list (newest first).</summary>
public sealed record AiChatSessionSummary(string SessionId, string Title, DateTime UpdatedAt);
