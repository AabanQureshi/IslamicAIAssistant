using System.ComponentModel.DataAnnotations;

namespace IslamCopilot.Server.Data.EF;

public class ChatMessage : AuditEntityBase
{
    [Key]
    public long Id { get; set; }

    [MaxLength(100)]
    public string SessionId { get; set; } = string.Empty;

    [MaxLength(20)]
    public string Role { get; set; } = string.Empty; // user | assistant | system

    public string Content { get; set; } = string.Empty;

    public int TokensIn { get; set; }

    public int TokensOut { get; set; }

    /// <summary>JSON array of citation objects attached to the assistant message.</summary>
    public string? CitationsJson { get; set; }

    public int Sequence { get; set; }
}
