using IslamCopilot.Server.Data;

namespace IslamCopilot.ServiceContracts.Features.Subscription
{
    /// <summary>
    /// Service contract for managing user credit balances and transactions.
    /// </summary>
    public interface ICreditService
    {
        Task<CreditBalance?> GetBalanceAsync(string userId);
        Task<int> ConsumeCreditsAsync(string userId, int amount, string reason);
        Task<int> AddCreditsAsync(string userId, int amount, string reason);
    }
}
