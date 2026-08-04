using IslamCopilot.Common.Enums;

namespace IslamCopilot.ServiceContracts.Features.Promotions;

public class PromoCampaignModel
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public PromoCampaignType Type { get; set; }
    public int CreditsAmount { get; set; }
    public int? PercentBonus { get; set; }
    public PromoTargetType TargetType { get; set; }
    public IReadOnlyList<string> TargetUserIds { get; set; } = [];
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public bool IsActive { get; set; }
    public int? MaxRedemptionsPerUser { get; set; }
    public int RedemptionsCount { get; set; }
}

public class PromoCampaignInput
{
    public string Name { get; set; } = string.Empty;
    public PromoCampaignType Type { get; set; }
    public int CreditsAmount { get; set; }
    public int? PercentBonus { get; set; }
    public PromoTargetType TargetType { get; set; }
    public List<string> TargetUserIds { get; set; } = [];
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public bool IsActive { get; set; }
    public int? MaxRedemptionsPerUser { get; set; }
}
