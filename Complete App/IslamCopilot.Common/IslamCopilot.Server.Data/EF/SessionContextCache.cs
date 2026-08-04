using System.ComponentModel.DataAnnotations;

namespace IslamCopilot.Server.Data.EF;

/// <summary>
/// Binary-serialized LLM context per session. Invalidated (deleted) whenever a
/// message is appended; rebuilt lazily on the next chat turn.
/// </summary>
public class SessionContextCache
{
    [Key, MaxLength(100)]
    public string SessionId { get; set; } = string.Empty;

    public byte[] ContextBlob { get; set; } = [];

    public int ContextTokens { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
