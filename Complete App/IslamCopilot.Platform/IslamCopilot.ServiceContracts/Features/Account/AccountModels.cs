using IslamCopilot.Common.Enums;

namespace IslamCopilot.ServiceContracts.Features.Account;

public class UserPreferencesModel
{
    public string UserId { get; set; } = string.Empty;
    public IReadOnlyList<string> Languages { get; set; } = [];
    public IReadOnlyList<string> Interests { get; set; } = [];
    public KnowledgeLevel KnowledgeLevel { get; set; }
    public bool HasCompletedOnboarding { get; set; }
}

public class UserPreferencesInput
{
    public List<string> Languages { get; set; } = [];
    public List<string> Interests { get; set; } = [];
    public KnowledgeLevel KnowledgeLevel { get; set; }
    public bool HasCompletedOnboarding { get; set; }
}

public class AccountProfileModel
{
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool EmailConfirmed { get; set; }
    public bool TwoFactorEnabled { get; set; }
    public SubscriptionStatus SubscriptionStatus { get; set; }
    public int CreditsRemaining { get; set; }
    public int TokensUsed30d { get; set; }
}

public class UsageSummaryModel
{
    public int CreditsRemaining { get; set; }
    public int TotalTokensIn { get; set; }
    public int TotalTokensOut { get; set; }
    public IReadOnlyList<LedgerEntryModel> Ledger { get; set; } = [];
}

public class LedgerEntryModel
{
    public long Id { get; set; }
    public int Amount { get; set; }
    public int? ContextTokens { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class ChangeEmailRequest
{
    public string NewEmail { get; set; } = string.Empty;
}

public class DeleteAccountRequest
{
    public string Password { get; set; } = string.Empty;
}
