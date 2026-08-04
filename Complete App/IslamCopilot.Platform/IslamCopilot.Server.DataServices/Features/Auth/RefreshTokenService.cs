using IslamCopilot.Server.Data.EF;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using System.Text;

namespace IslamCopilot.Server.DataServices.Features.Auth;

/// <summary>
/// Refresh-token lifecycle: issue, rotate (with family-based reuse detection),
/// and revoke. Tokens are stored as SHA-256 hashes; the raw value is shown once.
/// </summary>
public class RefreshTokenService
{
    private readonly IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> _factory;
    private readonly ILogger<RefreshTokenService> _logger;

    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);

    public RefreshTokenService(
        IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> factory,
        ILogger<RefreshTokenService> logger)
    {
        _factory = factory;
        _logger = logger;
    }

    /// <summary>Creates a new refresh token (new family) and returns the raw token.</summary>
    public async Task<string> IssueAsync(string userId, CancellationToken ct)
    {
        var raw = GenerateRawToken();
        var hash = Hash(raw);

        await using var db = await _factory.CreateDbContextAsync(ct);
        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = userId,
            TokenHash = hash,
            FamilyId = Guid.NewGuid().ToString("N"),
            ExpiresAtUtc = DateTime.UtcNow.Add(Lifetime)
        });
        await db.SaveChangesAsync(ct);

        return raw;
    }

    /// <summary>
    /// Rotates a refresh token. Returns the new raw token, or null if rejected.
    /// If the presented token was already rotated/revoked, the whole family is
    /// revoked (token theft) and all family members are invalidated.
    /// </summary>
    public async Task<string?> RotateAsync(string rawToken, string userId, CancellationToken ct)
    {
        var hash = Hash(rawToken);

        await using var db = await _factory.CreateDbContextAsync(ct);

        var token = await db.RefreshTokens
            .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        if (token is null)
            return null;

        if (token.UserId != userId)
        {
            await RevokeFamilyAsync(token.FamilyId, db, ct);
            return null;
        }

        if (token.RevokedAtUtc is not null)
        {
            // A rotated token was presented again → likely stolen → kill the family.
            _logger.LogWarning("Refresh token reuse detected (family {Family}) — revoking family", token.FamilyId);
            await RevokeFamilyAsync(token.FamilyId, db, ct);
            return null;
        }

        if (token.ExpiresAtUtc < DateTime.UtcNow)
            return null;

        var newRaw = GenerateRawToken();
        var newHash = Hash(newRaw);

        token.RevokedAtUtc = DateTime.UtcNow;
        token.ReplacedByHash = newHash;

        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = userId,
            TokenHash = newHash,
            FamilyId = token.FamilyId,
            ExpiresAtUtc = DateTime.UtcNow.Add(Lifetime)
        });

        await db.SaveChangesAsync(ct);
        return newRaw;
    }

    /// <summary>Revokes every active token for a user (logout, password change, 2FA toggle).</summary>
    public async Task RevokeAllAsync(string userId, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var now = DateTime.UtcNow;

        await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAtUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAtUtc, now), ct);
    }

    /// <summary>Lists the user's active sessions (refresh-token families).</summary>
    public async Task<IReadOnlyList<ActiveSession>> GetActiveSessionsAsync(string userId, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var sessions = await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAtUtc == null)
            .GroupBy(t => t.FamilyId)
            .Select(g => new ActiveSession(
                g.Key,
                g.Max(t => t.ExpiresAtUtc),
                g.Max(t => t.CreatedAtUtc)))
            .OrderByDescending(s => s.CreatedAtUtc)
            .AsNoTracking()
            .ToListAsync(ct);

        return sessions;
    }

    /// <summary>Revokes one session (family) by family id.</summary>
    public async Task RevokeSessionAsync(string userId, string familyId, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var now = DateTime.UtcNow;

        await db.RefreshTokens
            .Where(t => t.UserId == userId && t.FamilyId == familyId && t.RevokedAtUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAtUtc, now), ct);
    }

    private static async Task RevokeFamilyAsync(
        string familyId,
        IslamCopilot.Server.Data.Data.IslamCopilotDbContext db,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        await db.RefreshTokens
            .Where(t => t.FamilyId == familyId && t.RevokedAtUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAtUtc, now), ct);
    }

    private static string GenerateRawToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(bytes);
    }

    private static string Hash(string rawToken)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken))).ToLowerInvariant();
}

public sealed record ActiveSession(string FamilyId, DateTime ExpiresAtUtc, DateTime CreatedAtUtc);
