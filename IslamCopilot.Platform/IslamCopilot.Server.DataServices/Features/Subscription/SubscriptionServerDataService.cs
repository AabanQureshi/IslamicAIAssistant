using Microsoft.EntityFrameworkCore;
using IslamCopilot.Server.Data;
using IslamCopilot.ServiceContracts.Features.Subscription;

namespace IslamCopilot.Server.DataServices.Features.Subscription
{
    internal class SubscriptionServerDataService : ISubscriptionService
    {
        private readonly AppDbContext context;

        public SubscriptionServerDataService(AppDbContext context)
        {
            this.context = context;
        }

        public async Task<Plan?> GetPlanAsync(string planId)
        {
            return await context.Plans
                .FirstOrDefaultAsync(p => p.Id == planId && p.IsActive);
        }

        public async Task<List<Plan>> GetPlansAsync()
        {
            return await context.Plans
                .Where(p => p.IsActive)
                .OrderBy(p => p.Price)
                .ToListAsync();
        }

        public async Task<UserSubscription?> GetUserSubscriptionAsync(string userId)
        {
            return await context.UserSubscriptions
                .Include(s => s.Plan)
                .Where(s => s.UserId == userId && !s.IsDeleted)
                .OrderByDescending(s => s.CreatedAt)
                .FirstOrDefaultAsync();
        }
    }
}
