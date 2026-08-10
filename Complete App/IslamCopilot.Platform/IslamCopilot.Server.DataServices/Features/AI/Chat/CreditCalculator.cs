using IslamCopilot.Server.Data.EF;
using Microsoft.EntityFrameworkCore;

namespace IslamCopilot.Server.DataServices.Features.AI.Chat;

/// <summary>
/// Credits = f(context tokens), per the subscription model: credits are consumed by
/// total processed context, not request count. Debits are written to the ledger and
/// applied to the user's active subscription.
/// </summary>
public class CreditCalculator
{
    private readonly IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> _factory;
    private readonly AiCreditsOptions _options;

    public CreditCalculator(
        IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> factory,
        AiCreditsOptions options)
    {
        _factory = factory;
        _options = options;
    }

    /// <summary>Rounds up: any context consumption costs at least 1 credit.</summary>
    public int CalculateCredits(int totalTokens)
        => Math.Max(1, (int)Math.Ceiling(totalTokens / (double)_options.TokensPerCredit));

    /// <summary>
    /// Returns the user's current remaining credits, or 0 if no active subscription.
    /// </summary>
    public async Task<int> GetRemainingCreditsAsync(string userId, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var subscription = await db.Subscriptions
            .AsNoTracking()
            .FirstOrDefaultAsync(s =>
                s.UserId == userId &&
                s.Status == IslamCopilot.Common.Enums.SubscriptionStatus.Active &&
                !s.IsDeleted, ct);

        if (subscription is null)
            return 0;

        return subscription.CreditsRemaining;
    }

    /// <summary>
    /// Writes a credit transaction and decrements the user's balance.
    /// Returns true when the debit was applied; false when the balance is insufficient
    /// (in which case no ledger row is persisted). ReferenceId keeps the debit
    /// idempotent (one debit per chat turn). Premium-tier users are not metered, and
    /// the AiCredits:Unlimited config event skips metering for everyone.
    /// </summary>
    public async Task<bool> DebitAsync(
        string userId,
        int credits,
        int? contextTokens,
        string referenceId,
        CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        // Unlimited-usage event (AiCredits:Unlimited): no metering, no ledger row.
        if (_options.Unlimited)
            return true;

        // Premium tier: chat is unlimited — skip the per-message debit entirely.
        var isPremium = await (
            from s in db.Subscriptions
            join p in db.Plans on s.PlanId equals p.Id
            where s.UserId == userId
                && s.Status == IslamCopilot.Common.Enums.SubscriptionStatus.Active
                && !s.IsDeleted
                && p.Tier == "premium"
            select s.Id).AnyAsync(ct);
        if (isPremium)
            return true;

        var existing = await db.CreditTransactions
            .AnyAsync(t => t.ReferenceId == referenceId, ct);
        if (existing)
            return true; // already debited this turn

        db.CreditTransactions.Add(new CreditTransaction
        {
            UserId = userId,
            Amount = -credits,
            ContextTokens = contextTokens,
            Reason = "AI chat context consumption",
            ReferenceId = referenceId,
            CreatedBy = userId
        });

        // Atomic decrement guarded by the balance — concurrent turns cannot lose an
        // update (the read-modify-write race) and the balance never goes below zero.
        int updated = await db.Subscriptions
            .Where(s =>
                s.UserId == userId &&
                s.Status == IslamCopilot.Common.Enums.SubscriptionStatus.Active &&
                !s.IsDeleted &&
                s.CreditsRemaining >= credits)
            .ExecuteUpdateAsync(
                s => s.SetProperty(x => x.CreditsRemaining, x => x.CreditsRemaining - credits),
                ct);

        if (updated == 0)
            return false; // insufficient credits — discard the pending ledger row

        await db.SaveChangesAsync(ct);
        return true;
    }
}
