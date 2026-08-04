using System.ComponentModel.DataAnnotations;

namespace IslamCopilot.Server.Data.EF;

/// <summary>
/// Persisted refresh token. Stored as a SHA-256 hash — the raw token is only ever
/// held by the client. Rotation: each refresh revokes the old token and issues a
/// new one in the same family. Presenting a revoked token signals theft and revokes
/// the whole family.
/// </summary>
public class RefreshToken
{
    [Key]
    public long Id { get; set; }

    [MaxLength(450)]
    public string UserId { get; set; } = string.Empty;

    /// <summary>SHA-256 hex digest of the raw refresh token.</summary>
    [MaxLength(64)]
    public string TokenHash { get; set; } = string.Empty;

    /// <summary>Links tokens produced by the same original login (rotation chain).</summary>
    [MaxLength(100)]
    public string FamilyId { get; set; } = string.Empty;

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime? RevokedAtUtc { get; set; }

    /// <summary>Hash of the token that replaced this one (rotation lineage).</summary>
    [MaxLength(64)]
    public string? ReplacedByHash { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
