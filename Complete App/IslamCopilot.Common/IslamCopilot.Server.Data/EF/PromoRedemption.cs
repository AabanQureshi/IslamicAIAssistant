using System.ComponentModel.DataAnnotations;

namespace IslamCopilot.Server.Data.EF;

/// <summary>
/// Ledger row recording that a user redeemed a campaign. Backs the per-user
/// redemption cap and idempotency.
/// </summary>
public class PromoRedemption
{
    [Key]
    public long Id { get; set; }

    [MaxLength(100)]
    public string CampaignId { get; set; } = string.Empty;

    [MaxLength(450)]
    public string UserId { get; set; } = string.Empty;

    public DateTime RedeemedAt { get; set; } = DateTime.UtcNow;
}
