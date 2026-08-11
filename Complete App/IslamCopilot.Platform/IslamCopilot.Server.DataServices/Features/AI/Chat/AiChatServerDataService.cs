using IslamCopilot.AI.ChatClients;
using IslamCopilot.AI.Models.Enums;
using IslamCopilot.AI.Planner;
using IslamCopilot.ServiceContracts.Features.AI.Chat;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace IslamCopilot.Server.DataServices.Features.AI.Chat;

/// <summary>
/// Orchestrates one chat turn: session context → QUE → Planner → streamed generation
/// → persist messages + context cache → debit credits → citations + validation.
/// Yields SSE events to the controller.
/// </summary>
public class AiChatServerDataService : IAiChatDataService
{
    private readonly IQueryUnderstandingEngine _que;
    private readonly IPlanner _planner;
    private readonly IChatClient _chatClient;
    private readonly ChatSessionService _sessions;
    private readonly CreditCalculator _credits;
    private readonly ILogger<AiChatServerDataService> _logger;

    public AiChatServerDataService(
        IQueryUnderstandingEngine que,
        IPlanner planner,
        IChatClient chatClient,
        ChatSessionService sessions,
        CreditCalculator credits,
        ILogger<AiChatServerDataService> logger)
    {
        _que = que;
        _planner = planner;
        _chatClient = chatClient;
        _sessions = sessions;
        _credits = credits;
        _logger = logger;
    }

    public async IAsyncEnumerable<AiChatEvent> StreamChatAsync(
        AiChatRequest request,
        string userId,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        // AI provider not configured: surface a friendly state and stop, before QUE/planner
        // retrieval/embedding can throw. This is what keeps /app/chat from 500ing on a
        // missing NVIDIA/Ollama key — the eager OpenAIClient ctor used to throw at DI time.
        if (!_chatClient.IsConfigured)
        {
            yield return new AiChatStatusEvent(string.Empty, "AI chat isn't configured", "Unknown");
            yield return new AiChatTokenEvent(ChatClient.NotConfiguredMessage);
            yield return new AiChatDoneEvent(0, Array.Empty<IslamCopilot.ServiceContracts.Features.AI.Chat.AiCitation>());
            yield break;
        }

        // ── QUE: understand the query ──
        var understanding = await _que.UnderstandQueryAsync(request.Message, cancellationToken);

        // ── Planner: estimate → strategy → retrieve → assemble ──
        var plan = await _planner.ExecutePlanAsync(understanding, cancellationToken);

        // Session is created only after QUE/planner succeeded — a provider failure on the
        // first turn no longer leaves an orphan "New conversation" session in the rail.
        var sessionId = await _sessions.GetOrCreateSessionAsync(userId, request.SessionId, cancellationToken);
        var priorTurns = await _sessions.GetConversationTurnsAsync(sessionId, userId, cancellationToken);

        yield return new AiChatStatusEvent(sessionId, plan.StatusMessage, understanding.Operation.ToString());

        // ── Route model tier (cheap vs premium) ──
        var tier = ModelRouter.SelectTier(understanding.Operation);
        _logger.LogInformation("Chat turn: operation={Operation} tier={Tier} strategy={Strategy}",
            understanding.Operation, tier, plan.Telemetry.StrategyName);

        // ── Stream generation ──
        var assistantContent = new System.Text.StringBuilder();
        await foreach (var delta in _chatClient.GenerateStreamingResponseAsync(
            plan.Context, understanding.Operation, cancellationToken, plan.Retrieval.Contents.Any(), understanding.Language,
            history: priorTurns.Select(t => (t.Role, t.Content)).ToList()))
        {
            assistantContent.Append(delta);
            yield return new AiChatTokenEvent(delta);
        }

        // ── Validation: evidence must back retrieval-backed answers. Compute the
        //    unverified suffix BEFORE persisting so the stored assistant message and
        //    the streamed text agree. Citations and verification use the strategy-rendered
        //    subset (plan.UsedContents) — not the full raw retrieval — so they reflect
        //    exactly the evidence the model saw. ──
        bool verified = ResponseValidator.IsVerified(understanding.Operation, plan.UsedContents);
        string unverifiedSuffix = verified ? string.Empty : ResponseValidator.BuildUnverifiedSuffix();
        assistantContent.Append(unverifiedSuffix);

        // ── Persist the exchange ──
        int userTokens = EstimateTokens(request.Message.Length + plan.Context.Length);
        int outTokens = EstimateTokens(assistantContent.Length);

        var citations = CitationEngine.Build(plan.UsedContents);
        var citationsJson = JsonSerializer.Serialize(citations);

        // The unverified note belongs on the displayed message but must NOT leak into the
        // cached conversation history — otherwise every later turn re-reads it as model
        // text and "I couldn't verify" poisons long threads. Strip it for the cache write.
        var storedContent = assistantContent.ToString();
        var cacheContent = verified ? storedContent : storedContent[..^unverifiedSuffix.Length];

        // Both turns appended in a single locked context-cache write, and the session is
        // titled from its first user message. A DB hiccup here must NOT fail a turn whose
        // answer already streamed to the client — log and continue; done still fires.
        try
        {
            await _sessions.AppendMessageAsync(sessionId, "user", request.Message, userTokens, 0, null, userId, cancellationToken);
            await _sessions.EnsureSessionTitleAsync(sessionId, userId, request.Message, cancellationToken);
            await _sessions.AppendMessageAsync(sessionId, "assistant", storedContent, userTokens, outTokens, citationsJson, userId, cancellationToken);
            await _sessions.AppendToContextCacheAsync(
                sessionId,
                userId,
                [
                    new ChatSessionService.CachedTurn("user", request.Message),
                    new ChatSessionService.CachedTurn("assistant", cacheContent)
                ],
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to persist chat turn for session {SessionId}", sessionId);
        }

        if (!verified)
            yield return new AiChatTokenEvent(unverifiedSuffix);

        // ── Credits: context consumption, unique per LLM call so repeating the same
        //    question is billed for each ask (the message hash stays informative) ──
        var messageHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(request.Message)));
        var referenceId = $"{sessionId}:{messageHash[..16]}:{Guid.NewGuid():N}";
        int credits = _credits.CalculateCredits(userTokens + outTokens);
        int debited = await _credits.DebitAsync(userId, credits, userTokens + outTokens, referenceId, cancellationToken);
        if (debited < 0)
        {
            // Refuse the turn: insufficient credits. Throwing surfaces an SSE error frame
            // via the controller's catch-all, matching the existing error contract.
            throw new InvalidOperationException("You have run out of credits. Please upgrade your plan or top up your account.");
        }

        // Report what was actually consumed: 0 when metering was skipped (Unlimited event
        // or premium tier) — never the theoretical cost for a turn that billed nothing.
        yield return new AiChatDoneEvent(Math.Max(0, debited), citations);
    }

    private static int EstimateTokens(int charCount) => charCount / 4;

    public async Task<IReadOnlyList<AiChatMessageModel>> GetSessionMessagesAsync(
        string sessionId,
        string userId,
        CancellationToken cancellationToken)
    {
        var rows = await _sessions.GetMessagesAsync(sessionId, userId, cancellationToken);
        return rows.Select(m => new AiChatMessageModel(m.Role, m.Content, m.CitationsJson)).ToList();
    }

    public Task<IReadOnlyList<AiChatSessionSummary>> ListSessionsAsync(
        string userId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken)
        => _sessions.ListSessionsAsync(userId, pageNumber, pageSize, cancellationToken);
}
