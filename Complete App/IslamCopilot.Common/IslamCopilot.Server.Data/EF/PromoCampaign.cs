using System.ComponentModel.DataAnnotations;
using IslamCopilot.Common.Enums;

namespace IslamCopilot.Server.Data.EF;

/// <summary>
/// Admin-configurable credit campaign. Applied at runtime (registration + daily worker)
/// with no code changes required to launch one.
/// </summary>
public class PromoCampaign : AuditEntityBase
{
    [Key]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public PromoCampaignType Type { get; set; }

    /// <summary>Credit amount for CreditGrant / baseline for CreditRefresh.</summary>
    public int CreditsAmount { get; set; }

    /// <summary>Percent for CreditPercentBonus (1..100); null otherwise.</summary>
    public int? PercentBonus { get; set; }

    public PromoTargetType TargetType { get; set; }

    /// <summary>Comma-separated user ids, only when TargetType == SpecificUsers.</summary>
    public string? TargetUserIdsJson { get; set; }

    public DateTime StartsAtUtc { get; set; }

    public DateTime EndsAtUtc { get; set; }

    public bool IsActive { get; set; }

    /// <summary>Null = unlimited redemptions per user.</summary>
    public int? MaxRedemptionsPerUser { get; set; }
}
