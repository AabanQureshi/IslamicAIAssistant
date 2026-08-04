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
