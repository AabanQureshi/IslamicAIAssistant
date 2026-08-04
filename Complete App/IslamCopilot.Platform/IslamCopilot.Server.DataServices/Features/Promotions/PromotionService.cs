using IslamCopilot.Common.Enums;
using IslamCopilot.Server.Data.EF;
using IslamCopilot.ServiceContracts.Features.Promotions;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using SubscriptionEntity = IslamCopilot.Server.Data.EF.Subscription;

namespace IslamCopilot.Server.DataServices.Features.Promotions;

/// <summary>
/// Evaluates and applies active promo campaigns for a user. Idempotent per
/// campaign+user (unique redemption row + unique credit-txn reference).
/// </summary>
public class PromotionService : IPromotionService
{
    private readonly IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> _factory;

    public PromotionService(IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> factory)
    {
        _factory = factory;
    }

    public async Task ApplyToUserAsync(string userId, bool isNewUser, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var now = DateTime.UtcNow;
        var campaigns = await db.PromoCampaigns
            .Where(c => c.IsActive && c.StartsAtUtc <= now && c.EndsAtUtc >= now && !c.IsDeleted)
            .AsNoTracking()
            .ToListAsync(ct);

        foreach (var campaign in campaigns)
        {
            if (!IsEligible(campaign, userId, isNewUser))
                continue;

            // Per-user cap check.
            if (campaign.MaxRedemptionsPerUser.HasValue)
            {
                var existing = await db.PromoRedemptions
                    .CountAsync(r => r.CampaignId == campaign.Id && r.UserId == userId, ct);
                if (existing >= campaign.MaxRedemptionsPerUser.Value)
                    continue;
            }

            // Idempotency guard (unique index on (CampaignId, UserId)).
            var alreadyRedeemed = await db.PromoRedemptions
                .AnyAsync(r => r.CampaignId == campaign.Id && r.UserId == userId, ct);
            if (alreadyRedeemed)
                continue;

            var subscription = await db.Subscriptions
                .FirstOrDefaultAsync(s => s.UserId == userId && !s.IsDeleted, ct);

            if (subscription is null)
            {
                subscription = new SubscriptionEntity
                {
                    UserId = userId,
                    PlanId = "free",
                    Status = SubscriptionStatus.Active,
                    CreditsRemaining = 0,
                    CreatedBy = userId
                };
                db.Subscriptions.Add(subscription);
            }

            int delta = campaign.Type switch
            {
                PromoCampaignType.CreditGrant => campaign.CreditsAmount,
                PromoCampaignType.CreditPercentBonus when campaign.PercentBonus.HasValue
                    => (int)Math.Round(subscription.CreditsRemaining * campaign.PercentBonus.Value / 100d),
                _ => 0
            };

            if (campaign.Type == PromoCampaignType.CreditRefresh)
            {
                subscription.CreditsRemaining = campaign.CreditsAmount;
            }
            else
            {
                subscription.CreditsRemaining = Math.Max(0, subscription.CreditsRemaining + delta);
            }
            subscription.UpdatedAt = now;

            db.CreditTransactions.Add(new CreditTransaction
            {
                UserId = userId,
                Amount = delta,
                Reason = campaign.Name,
                ReferenceId = $"{campaign.Id}:{userId}",
                CreatedBy = userId
            });

            db.PromoRedemptions.Add(new PromoRedemption
            {
                CampaignId = campaign.Id,
                UserId = userId,
                RedeemedAt = now
            });

            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                // Lost a concurrent redemption race (unique index on campaign+user) —
                // the other request already applied it; skip without crediting twice.
                db.ChangeTracker.Clear();
            }
        }
    }

    private static bool IsEligible(PromoCampaign campaign, string userId, bool isNewUser)
        => campaign.TargetType switch
        {
            PromoTargetType.AllUsers => true,
            PromoTargetType.NewUsers => isNewUser,
            PromoTargetType.SpecificUsers => IsInSpecificUsers(campaign.TargetUserIdsJson, userId),
            _ => false
        };

    private static bool IsInSpecificUsers(string? json, string userId)
    {
        if (string.IsNullOrWhiteSpace(json))
            return false;

        try
        {
            var ids = JsonSerializer.Deserialize<List<string>>(json) ?? [];
            return ids.Contains(userId);
        }
        catch
        {
            return false;
        }
    }
}
