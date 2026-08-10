using IslamCopilot.Common.Enums;

namespace IslamCopilot.ServiceContracts.Features.Subscription;

public class PlanModel
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Tier { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public BillingPeriod BillingPeriod { get; set; }
    public int CreditsPerPeriod { get; set; }
}

public class SubscriptionModel
{
    public string Id { get; set; } = string.Empty;
    public string PlanId { get; set; } = string.Empty;
    public SubscriptionStatus Status { get; set; }
    public DateTime? CurrentPeriodEnd { get; set; }
    public int CreditsRemaining { get; set; }

    /// <summary>True when the AiCredits:Unlimited config event is active (no metering).</summary>
    public bool IsUnlimited { get; set; }
}

public class UsageLedgerModel
{
    public long Id { get; set; }
    public int Amount { get; set; }
    public int? ContextTokens { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
