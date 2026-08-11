using IslamCopilot.Common.Enums;

namespace IslamCopilot.ServiceContracts.Features.Admin;

public class AdminUserFilter
{
    public string? Email { get; set; }
    public string? Role { get; set; }
    public bool? DisabledOnly { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public class AdminUserModel
{
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool EmailConfirmed { get; set; }
    public bool TwoFactorEnabled { get; set; }
    public bool IsDisabled { get; set; }
    public DateTimeOffset? LockoutEnd { get; set; }
    public IReadOnlyList<string> Roles { get; set; } = [];
}

public class AdminUserDetailModel : AdminUserModel
{
    public SubscriptionStatus SubscriptionStatus { get; set; }
    public int CreditsRemaining { get; set; }
    public int TotalTokensIn { get; set; }
    public int TotalTokensOut { get; set; }
}

public class AiUsageModel
{
    public DateTime Date { get; set; }
    public int TokensIn { get; set; }
    public int TokensOut { get; set; }
    public decimal EstimatedCost { get; set; }
}

public class AuditFilter
{
    public string? UserId { get; set; }
    public string? Action { get; set; }
    public DateTime? FromUtc { get; set; }
    public DateTime? ToUtc { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public class AuditEntryModel
{
    public long Id { get; set; }
    public string? UserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class PlanInput
{
    public string Name { get; set; } = string.Empty;
    public string Tier { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public BillingPeriod BillingPeriod { get; set; }
    public int CreditsPerPeriod { get; set; }
    public bool IsActive { get; set; }
}

public class PlanAdminModel
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Tier { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public BillingPeriod BillingPeriod { get; set; }
    public int CreditsPerPeriod { get; set; }
    public bool IsActive { get; set; }
}

public class CreditAdjustmentRequest
{
    public int Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public class SubscriptionAdminModel
{
    public string Id { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public string PlanName { get; set; } = string.Empty;
    public SubscriptionStatus Status { get; set; }
    public int CreditsRemaining { get; set; }
    public DateTime? CurrentPeriodEnd { get; set; }
}

public class UsageRollupModel
{
    public int TotalSubscriptions { get; set; }
    public int ActiveSubscriptions { get; set; }
    public int CreditsGranted { get; set; }
    public int CreditsDebited { get; set; }
    public long TotalTokensIn { get; set; }
    public long TotalTokensOut { get; set; }
    public decimal EstimatedCost { get; set; }
}

public class FeedbackAdminModel
{
    public string Id { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public FeedbackType FeedbackType { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ReferralAdminModel
{
    public string ReferrerEmail { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public int BonusCredits { get; set; }
    public int Redemptions { get; set; }
    public int RedeemedCredits { get; set; }
}
