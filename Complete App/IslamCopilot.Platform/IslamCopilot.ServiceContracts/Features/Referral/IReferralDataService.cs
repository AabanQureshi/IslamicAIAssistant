namespace IslamCopilot.ServiceContracts.Features.Referral;

public interface IReferralDataService
{
    Task<ReferralCodeModel> GetOrCreateCodeAsync(string userId, CancellationToken ct);
    Task<bool> RedeemAsync(string userId, string code, CancellationToken ct);
}
