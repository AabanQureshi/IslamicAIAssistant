using IslamCopilot.Server.Data;

namespace IslamCopilot.ServiceContracts.Features.Subscription
{
    /// <summary>
    /// Service contract for managing subscription plans and user subscriptions.
    /// </summary>
    public interface ISubscriptionService
    {
        Task<Plan?> GetPlanAsync(string planId);
        Task<List<Plan>> GetPlansAsync();
        Task<UserSubscription?> GetUserSubscriptionAsync(string userId);
    }
}
