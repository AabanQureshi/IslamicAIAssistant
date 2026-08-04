namespace IslamCopilot.ServiceContracts.Features.Referral;

public class ReferralCodeModel
{
    public string Code { get; set; } = string.Empty;
    public int BonusCredits { get; set; }
}

public class RedeemReferralRequest
{
    public string Code { get; set; } = string.Empty;
}
