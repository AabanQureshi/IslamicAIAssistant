using System.ComponentModel.DataAnnotations;

namespace IslamCopilot.Server.Data.EF;

public class CreditTransaction : AuditEntityBase
{
    [Key]
    public long Id { get; set; }

    [MaxLength(450)]
    public string UserId { get; set; } = string.Empty;

    /// <summary>Positive = grant, negative = debit.</summary>
    public int Amount { get; set; }

    /// <summary>Context tokens consumed for this transaction (debits).</summary>
    public int? ContextTokens { get; set; }

    [MaxLength(200)]
    public string Reason { get; set; } = string.Empty;

    /// <summary>Idempotency key — one debit per chat turn.</summary>
    [MaxLength(100)]
    public string? ReferenceId { get; set; }
}
