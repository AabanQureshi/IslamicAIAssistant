using System;
using IslamCopilot.Server.Data.EF;
using IslamCopilot.ServiceContracts.Features.AI.Chat;
using Microsoft.EntityFrameworkCore;
using MessagePack;

namespace IslamCopilot.Server.DataServices.Features.AI.Chat;

/// <summary>
/// Session + message persistence, plus the binary LLM context cache per session.
/// The cache stores the last N turns serialized with MessagePack so the context
/// window can be rebuilt with a single deserialize instead of re-serializing rows.
/// </summary>
public class ChatSessionService
{
    private readonly IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> _factory;

    // Last N turns kept in the binary context cache.
    private const int MaxCachedTurns = 20;

    // Placeholder title assigned to a brand-new session until its first user message
    // renames it.
    private const string DefaultTitle = "New conversation";

    // Serializes writes per session so concurrent turns in the same chat cannot
    // collide on sequence numbers or clobber each other's context-cache blob
    // (load-modify-save would otherwise drop one turn's context).
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim> _sessionLocks = new();

    public ChatSessionService(IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<string> GetOrCreateSessionAsync(string userId, string? sessionId, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        if (!string.IsNullOrWhiteSpace(sessionId))
        {
            var existing = await db.ChatSessions
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId, ct);
            if (existing is not null)
                return existing.Id;
        }

        var session = new ChatSession
        {
            UserId = userId,
            Title = DefaultTitle,
            CreatedBy = userId
        };
        db.ChatSessions.Add(session);
        await db.SaveChangesAsync(ct);
        return session.Id;
    }

    /// <summary>
    /// Titles a yet-untitled session from its first user message (single line, truncated),
    /// so the history rail stops showing a wall of "New conversation". No-op once the
    /// session already has a real title.
    /// </summary>
    public async Task EnsureSessionTitleAsync(string sessionId, string userId, string firstUserMessage, CancellationToken ct)
    {
        var gate = _sessionLocks.GetOrAdd(sessionId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        try
        {
            await using var db = await _factory.CreateDbContextAsync(ct);

            if (!await SessionOwnedByAsync(db, sessionId, userId, ct))
                return; // not the caller's session — refuse the write

            var session = await db.ChatSessions.FirstOrDefaultAsync(s => s.Id == sessionId, ct);
            if (session is null || session.Title != DefaultTitle)
                return; // already titled — never overwrite

            session.Title = ToTitle(firstUserMessage);
            session.UpdatedAt = DateTime.UtcNow;
            session.UpdatedBy = userId;
            await db.SaveChangesAsync(ct);
        }
        finally
        {
            gate.Release();
        }
    }

    private static string ToTitle(string message)
    {
        var single = string.Join(" ", message.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return single.Length <= 48 ? single : single[..48] + "…";
    }

    /// <summary>
    /// Rebuilds the conversation context for the LLM: prior turns from the binary cache
    /// (or rebuilt from rows when the cache is missing), each formatted as role: content.
    /// </summary>
    /// <summary>
    /// Returns the persisted messages for a session in chronological order (oldest first),
    /// used to restore the UI thread on page revisit. Empty when the session does not
    /// belong to the caller.
    /// </summary>
    public async Task<IReadOnlyList<(string Role, string Content, string? CitationsJson)>> GetMessagesAsync(
        string sessionId,
        string userId,
        CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        if (!await SessionOwnedByAsync(db, sessionId, userId, ct))
            return []; // not the caller's session — nothing to leak

        var rows = await db.ChatMessages
            .Where(m => m.SessionId == sessionId)
            .OrderBy(m => m.Sequence)
            .Select(m => new { m.Role, m.Content, m.CitationsJson })
            .AsNoTracking()
            .ToListAsync(ct);

        return rows.Select(m => (m.Role, m.Content, m.CitationsJson)).ToList();
    }

    /// <summary>
    /// Returns the caller's chat sessions, most-recently-updated first, paginated.
    /// Ownership is implicit in the filter — a user only ever sees their own sessions.
    /// </summary>
    public async Task<IReadOnlyList<AiChatSessionSummary>> ListSessionsAsync(
        string userId, int pageNumber, int pageSize, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        // A pageNumber below 1 (0 or negative) would make Skip negative and throw. Clamp
        // to 1 so the caller can't 500 the sessions rail with a bad page argument.
        var safePage = Math.Max(1, pageNumber);

        return await db.ChatSessions
            .AsNoTracking()
            .Where(s => s.UserId == userId)
            // Stable ordering: sessions sharing the same UpdatedAt (e.g. concurrent turns)
            // must not shuffle between pages. Id is the deterministic tiebreaker.
            .OrderByDescending(s => s.UpdatedAt)
            .ThenBy(s => s.Id)
            .Skip((safePage - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new AiChatSessionSummary(s.Id, s.Title, s.UpdatedAt))
            .ToListAsync(ct);
    }

    public async Task<string> GetConversationContextAsync(string sessionId, string userId, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        if (!await SessionOwnedByAsync(db, sessionId, userId, ct))
            return string.Empty; // not the caller's session — nothing to read or rebuild

        var cache = await db.SessionContextCaches
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.SessionId == sessionId, ct);

        if (cache is not null && cache.ContextBlob.Length > 0)
        {
            var turns = MessagePackSerializer.Deserialize<List<CachedTurn>>(cache.ContextBlob);
            return FormatTurns(turns);
        }

        // Cache miss — rebuild from the most recent messages, then persist.
        var messages = await db.ChatMessages
            .Where(m => m.SessionId == sessionId)
            .OrderByDescending(m => m.Sequence)
            .Take(MaxCachedTurns)
            .OrderBy(m => m.Sequence)
            .Select(m => new { m.Role, m.Content })
            .AsNoTracking()
            .ToListAsync(ct);

        var rebuilt = messages.Select(m => new CachedTurn(m.Role, m.Content)).ToList();
        await SaveContextCacheAsync(sessionId, userId, rebuilt, ct);
        return FormatTurns(rebuilt);
    }

    public async Task AppendMessageAsync(
        string sessionId,
        string role,
        string content,
        int tokensIn,
        int tokensOut,
        string? citationsJson,
        string userId,
        CancellationToken ct)
    {
        var gate = _sessionLocks.GetOrAdd(sessionId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        try
        {
            await using var db = await _factory.CreateDbContextAsync(ct);

            // Load the session with the ownership filter baked in (single round trip,
            // replaces the separate SessionOwnedByAsync check) so we can bump UpdatedAt.
            var session = await db.ChatSessions
                .FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId, ct);
            if (session is null)
                return; // not the caller's session — refuse the write
            session.UpdatedAt = DateTime.UtcNow;
            session.UpdatedBy = userId;

            int nextSequence = await db.ChatMessages
                .Where(m => m.SessionId == sessionId)
                .MaxAsync(m => (int?)m.Sequence) ?? 0;

            db.ChatMessages.Add(new ChatMessage
            {
                SessionId = sessionId,
                Role = role,
                Content = content,
                TokensIn = tokensIn,
                TokensOut = tokensOut,
                CitationsJson = citationsJson,
                Sequence = nextSequence + 1,
                CreatedBy = userId,
                UpdatedBy = userId
            });

            await db.SaveChangesAsync(ct);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>
    /// Appends this turn to the binary context cache and persists it.
    /// </summary>
    public Task AppendToContextCacheAsync(string sessionId, string userId, CachedTurn turn, CancellationToken ct)
        => AppendToContextCacheAsync(sessionId, userId, [turn], ct);

    /// <summary>
    /// Appends one or more turns to the binary context cache and persists them in a single
    /// locked read-modify-write, so concurrent turns cannot clobber each other's cache.
    /// Refuses to mutate a session the caller does not own.
    /// </summary>
    public async Task AppendToContextCacheAsync(
        string sessionId,
        string userId,
        IEnumerable<CachedTurn> turns,
        CancellationToken ct)
    {
        var gate = _sessionLocks.GetOrAdd(sessionId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        try
        {
            await using var db = await _factory.CreateDbContextAsync(ct);

            if (!await SessionOwnedByAsync(db, sessionId, userId, ct))
                return; // not the caller's session — refuse the cache write

            var cache = await db.SessionContextCaches
                .FirstOrDefaultAsync(c => c.SessionId == sessionId, ct);

            List<CachedTurn> all;
            if (cache is not null && cache.ContextBlob.Length > 0)
            {
                all = MessagePackSerializer.Deserialize<List<CachedTurn>>(cache.ContextBlob);
            }
            else
            {
                // rebuild from rows if cache is somehow missing
                var messages = await db.ChatMessages
                    .Where(m => m.SessionId == sessionId)
                    .OrderBy(m => m.Sequence)
                    .Select(m => new { m.Role, m.Content })
                    .AsNoTracking()
                    .ToListAsync(ct);
                all = messages.Select(m => new CachedTurn(m.Role, m.Content)).ToList();
            }

            all.AddRange(turns);
            if (all.Count > MaxCachedTurns)
                all = all[^MaxCachedTurns..];

            await SaveContextCacheAsync(sessionId, userId, all, ct);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task SaveContextCacheAsync(string sessionId, string userId, List<CachedTurn> turns, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        if (!await SessionOwnedByAsync(db, sessionId, userId, ct))
            return; // not the caller's session — refuse to mutate the cache

        var blob = MessagePackSerializer.Serialize(turns);
        var cache = await db.SessionContextCaches
            .FirstOrDefaultAsync(c => c.SessionId == sessionId, ct);

        if (cache is null)
        {
            db.SessionContextCaches.Add(new SessionContextCache
            {
                SessionId = sessionId,
                ContextBlob = blob,
                ContextTokens = EstimateTokens(blob.Length),
                UpdatedAt = DateTime.UtcNow
            });
        }
        else
        {
            cache.ContextBlob = blob;
            cache.ContextTokens = EstimateTokens(blob.Length);
            cache.UpdatedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(ct);
    }

    // Ownership check for session-scoped reads/writes — a session may only be read or
    // mutated by its owner. Runs server-side via Any(), never pulls sessions to memory.
    private static Task<bool> SessionOwnedByAsync(
        IslamCopilot.Server.Data.Data.IslamCopilotDbContext db,
        string sessionId,
        string userId,
        CancellationToken ct)
        => db.ChatSessions.AsNoTracking().AnyAsync(s => s.Id == sessionId && s.UserId == userId, ct);

    private static string FormatTurns(List<CachedTurn> turns)
        => string.Join("\n\n", turns.Select(t => $"{t.Role}: {t.Content}"));

    private static int EstimateTokens(int byteLength) => byteLength / 4;

    // Marker for MessagePack union so older cache blobs don't break.
    [MessagePackObject]
    public sealed record CachedTurn(
        [property: Key(0)] string Role,
        [property: Key(1)] string Content);
}
