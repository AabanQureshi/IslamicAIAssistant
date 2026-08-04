namespace IslamCopilot.ServiceContracts.Features.Promotions;

public interface IAdminPromotionService
{
    Task<IReadOnlyList<PromoCampaignModel>> GetCampaignsAsync(CancellationToken ct);
    Task<PromoCampaignModel> CreateCampaignAsync(PromoCampaignInput input, string operatorUserId, CancellationToken ct);
    Task<PromoCampaignModel> UpdateCampaignAsync(string id, PromoCampaignInput input, string operatorUserId, CancellationToken ct);
    Task DeleteCampaignAsync(string id, string operatorUserId, CancellationToken ct);
}
