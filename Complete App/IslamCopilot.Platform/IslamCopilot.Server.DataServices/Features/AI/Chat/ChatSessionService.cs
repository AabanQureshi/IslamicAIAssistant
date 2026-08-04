using IslamCopilot.Server.Data.EF;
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
            Title = "New conversation",
            CreatedBy = userId
        };
        db.ChatSessions.Add(session);
        await db.SaveChangesAsync(ct);
        return session.Id;
    }

    /// <summary>
    /// Rebuilds the conversation context for the LLM: prior turns from the binary cache
    /// (or rebuilt from rows when the cache is missing), each formatted as role: content.
    /// </summary>
    /// <summary>
    /// Returns the persisted messages for a session in chronological order (oldest first),
    /// used to restore the UI thread on page revisit.
    /// </summary>
    public async Task<IReadOnlyList<(string Role, string Content, string? CitationsJson)>> GetMessagesAsync(
        string sessionId,
        CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var rows = await db.ChatMessages
            .Where(m => m.SessionId == sessionId)
            .OrderBy(m => m.Sequence)
            .Select(m => new { m.Role, m.Content, m.CitationsJson })
            .AsNoTracking()
            .ToListAsync(ct);

        return rows.Select(m => (m.Role, m.Content, m.CitationsJson)).ToList();
    }

    public async Task<string> GetConversationContextAsync(string sessionId, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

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
        await SaveContextCacheAsync(sessionId, rebuilt, ct);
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
    public Task AppendToContextCacheAsync(string sessionId, CachedTurn turn, CancellationToken ct)
        => AppendToContextCacheAsync(sessionId, [turn], ct);

    /// <summary>
    /// Appends one or more turns to the binary context cache and persists them in a single
    /// locked read-modify-write, so concurrent turns cannot clobber each other's cache.
    /// </summary>
    public async Task AppendToContextCacheAsync(
        string sessionId,
        IEnumerable<CachedTurn> turns,
        CancellationToken ct)
    {
        var gate = _sessionLocks.GetOrAdd(sessionId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        try
        {
            await using var db = await _factory.CreateDbContextAsync(ct);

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

            await SaveContextCacheAsync(sessionId, all, ct);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task SaveContextCacheAsync(string sessionId, List<CachedTurn> turns, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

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

    private static string FormatTurns(List<CachedTurn> turns)
        => string.Join("\n\n", turns.Select(t => $"{t.Role}: {t.Content}"));

    private static int EstimateTokens(int byteLength) => byteLength / 4;

    // Marker for MessagePack union so older cache blobs don't break.
    [MessagePackObject]
    public sealed record CachedTurn(
        [property: Key(0)] string Role,
        [property: Key(1)] string Content);
}
