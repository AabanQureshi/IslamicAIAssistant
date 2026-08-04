using System.ComponentModel.DataAnnotations;
using IslamCopilot.Common.Enums;

namespace IslamCopilot.Server.Data.EF;

public class Plan : AuditEntityBase
{
    [Key]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Free | Premium | internal tiers.</summary>
    [MaxLength(50)]
    public string Tier { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public BillingPeriod BillingPeriod { get; set; }

    /// <summary>Monthly credit entitlement for the plan.</summary>
    public int CreditsPerPeriod { get; set; }

    public bool IsActive { get; set; }
}
