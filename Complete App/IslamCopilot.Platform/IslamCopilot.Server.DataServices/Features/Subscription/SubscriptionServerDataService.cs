using IslamCopilot.Server.Data.EF;
using IslamCopilot.Server.DataServices.Features.AI.Chat;
using IslamCopilot.ServiceContracts.Features.Subscription;
using Microsoft.EntityFrameworkCore;

namespace IslamCopilot.Server.DataServices.Features.Subscription;

public class SubscriptionServerDataService : ISubscriptionDataService
{
    private readonly IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> _factory;
    private readonly AiCreditsOptions _credits;

    public SubscriptionServerDataService(
        IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> factory,
        AiCreditsOptions credits)
    {
        _factory = factory;
        _credits = credits;
    }

    public async Task<IReadOnlyList<PlanModel>> GetPlansAsync(CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Plans
            .Where(p => p.IsActive && !p.IsDeleted)
            .OrderBy(p => p.Price)
            .Select(p => new PlanModel
            {
                Id = p.Id,
                Name = p.Name,
                Tier = p.Tier,
                Price = p.Price,
                BillingPeriod = p.BillingPeriod,
                CreditsPerPeriod = p.CreditsPerPeriod
            })
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<SubscriptionModel> GetSubscriptionAsync(string userId, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var sub = await db.Subscriptions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == userId && !s.IsDeleted, ct);

        if (sub is null)
            return new SubscriptionModel
            {
                Status = IslamCopilot.Common.Enums.SubscriptionStatus.None,
                IsUnlimited = _credits.Unlimited
            };

        return new SubscriptionModel
        {
            Id = sub.Id,
            PlanId = sub.PlanId,
            Status = sub.Status,
            CurrentPeriodEnd = sub.CurrentPeriodEnd,
            CreditsRemaining = sub.CreditsRemaining,
            IsUnlimited = _credits.Unlimited
        };
    }

    public async Task<IReadOnlyList<UsageLedgerModel>> GetUsageAsync(string userId, int take, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.CreditTransactions
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .Take(take)
            .Select(t => new UsageLedgerModel
            {
                Id = t.Id,
                Amount = t.Amount,
                ContextTokens = t.ContextTokens,
                Reason = t.Reason,
                CreatedAt = t.CreatedAt
            })
            .AsNoTracking()
            .ToListAsync(ct);
    }
}
