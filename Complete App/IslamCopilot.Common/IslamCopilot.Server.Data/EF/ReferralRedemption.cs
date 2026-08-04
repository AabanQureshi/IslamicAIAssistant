using System.ComponentModel.DataAnnotations;

namespace IslamCopilot.Server.Data.EF;

public class ReferralRedemption : AuditEntityBase
{
    [Key]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [MaxLength(100)]
    public string ReferralCodeId { get; set; } = string.Empty;

    [MaxLength(450)]
    public string RedeemedByUserId { get; set; } = string.Empty;

    public int BonusCredits { get; set; }
}
