using IslamCopilot.Common.Enums;
using IslamCopilot.Server.Data.EF;
using IslamCopilot.ServiceContracts.Features.Referral;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using SubscriptionEntity = IslamCopilot.Server.Data.EF.Subscription;

namespace IslamCopilot.Server.DataServices.Features.Referral;

public class ReferralServerDataService : IReferralDataService
{
    private readonly IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> _factory;

    public ReferralServerDataService(IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<ReferralCodeModel> GetOrCreateCodeAsync(string userId, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var existing = await db.ReferralCodes
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.UserId == userId && !r.IsDeleted, ct);

        if (existing is not null)
            return new ReferralCodeModel { Code = existing.Code, BonusCredits = existing.BonusCredits };

        var code = new ReferralCode
        {
            UserId = userId,
            Code = await GenerateUniqueCodeAsync(db, ct),
            BonusCredits = 50,
            CreatedBy = userId
        };
        db.ReferralCodes.Add(code);
        await db.SaveChangesAsync(ct);

        return new ReferralCodeModel { Code = code.Code, BonusCredits = code.BonusCredits };
    }

    public async Task<bool> RedeemAsync(string userId, string code, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var referral = await db.ReferralCodes
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Code == code && !r.IsDeleted, ct);
        if (referral is null || referral.UserId == userId)
            return false;

        var alreadyRedeemed = await db.ReferralRedemptions
            .AnyAsync(r => r.RedeemedByUserId == userId, ct);
        if (alreadyRedeemed)
            return false;

        // Credit both spendable balances. ReferenceId keys off the redemption
        // (unique on code+user) so the whole apply is idempotent.
        var referenceId = $"referral:{referral.Id}:{userId}";

        await ApplySubscriptionCreditAsync(db, userId, referral.BonusCredits,
            "Referral bonus", $"{referenceId}:bonus", userId, ct);
        await ApplySubscriptionCreditAsync(db, referral.UserId, referral.BonusCredits,
            "Referral reward", $"{referenceId}:reward", userId, ct);

        db.ReferralRedemptions.Add(new ReferralRedemption
        {
            ReferralCodeId = referral.Id,
            RedeemedByUserId = userId,
            BonusCredits = referral.BonusCredits,
            CreatedBy = userId
        });

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Lost a concurrent redemption race (unique index on code+user) —
            // the other request already applied it, so treat as redeemed without
            // crediting twice.
            db.ChangeTracker.Clear();
        }
        return true;
    }

    private static async Task<string> GenerateUniqueCodeAsync(
        IslamCopilot.Server.Data.Data.IslamCopilotDbContext db,
        CancellationToken ct)
    {
        // 8-char uppercase alphanumeric, regenerated until it clears the unique
        // index on Code. The index covers soft-deleted rows too, so check every row.
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ23456789";
        const int maxAttempts = 10;

        for (var attempt = 0; attempt < maxAttempts; attempt++)
        {
            var candidate = new string(
                Enumerable.Range(0, 8)
                    .Select(_ => chars[RandomNumberGenerator.GetInt32(chars.Length)])
                    .ToArray());

            var exists = await db.ReferralCodes.AnyAsync(r => r.Code == candidate, ct);
            if (!exists)
                return candidate;
        }

        throw new InvalidOperationException("Could not generate a unique referral code.");
    }

    private static async Task ApplySubscriptionCreditAsync(
        IslamCopilot.Server.Data.Data.IslamCopilotDbContext db,
        string userId,
        int credits,
        string reason,
        string referenceId,
        string createdBy,
        CancellationToken ct)
    {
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
                CreatedBy = createdBy
            };
            db.Subscriptions.Add(subscription);
        }

        subscription.CreditsRemaining = Math.Max(0, subscription.CreditsRemaining + credits);
        subscription.UpdatedAt = DateTime.UtcNow;

        db.CreditTransactions.Add(new CreditTransaction
        {
            UserId = userId,
            Amount = credits,
            Reason = reason,
            ReferenceId = referenceId,
            CreatedBy = createdBy
        });
    }
}
