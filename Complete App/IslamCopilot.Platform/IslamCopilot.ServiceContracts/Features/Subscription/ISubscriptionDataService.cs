namespace IslamCopilot.ServiceContracts.Features.Subscription;

public interface ISubscriptionDataService
{
    Task<IReadOnlyList<PlanModel>> GetPlansAsync(CancellationToken ct);
    Task<SubscriptionModel> GetSubscriptionAsync(string userId, CancellationToken ct);
    Task<IReadOnlyList<UsageLedgerModel>> GetUsageAsync(string userId, int take, CancellationToken ct);
}
