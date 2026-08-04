using System.ComponentModel.DataAnnotations;
using IslamCopilot.Common.Enums;

namespace IslamCopilot.Server.Data.EF;

public class Subscription : AuditEntityBase
{
    [Key]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [MaxLength(450)]
    public string UserId { get; set; } = string.Empty;

    [MaxLength(100)]
    public string PlanId { get; set; } = string.Empty;

    public SubscriptionStatus Status { get; set; }

    public DateTime? CurrentPeriodEnd { get; set; }

    public DateTime? CancelAt { get; set; }

    /// <summary>Credits remaining in the current period.</summary>
    public int CreditsRemaining { get; set; }
}
