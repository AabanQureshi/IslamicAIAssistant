using System.ComponentModel.DataAnnotations;

namespace IslamCopilot.Server.Data.EF;

public class ReferralCode : AuditEntityBase
{
    [Key]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [MaxLength(450)]
    public string UserId { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    public int BonusCredits { get; set; }
}
