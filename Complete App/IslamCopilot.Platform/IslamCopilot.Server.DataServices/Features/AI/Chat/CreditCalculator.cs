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

    // 1 credit per 1000 context tokens.
    private const int TokensPerCredit = 1000;

    public CreditCalculator(IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> factory)
    {
        _factory = factory;
    }

    /// <summary>Rounds up: any context consumption costs at least 1 credit.</summary>
    public int CalculateCredits(int totalTokens)
        => Math.Max(1, (int)Math.Ceiling(totalTokens / (double)TokensPerCredit));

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
    /// ReferenceId makes the debit idempotent (one debit per chat turn).
    /// </summary>
    public async Task DebitAsync(
        string userId,
        int credits,
        int? contextTokens,
        string referenceId,
        CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var existing = await db.CreditTransactions
            .AnyAsync(t => t.ReferenceId == referenceId, ct);
        if (existing)
            return; // already debited this turn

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
        await db.Subscriptions
            .Where(s =>
                s.UserId == userId &&
                s.Status == IslamCopilot.Common.Enums.SubscriptionStatus.Active &&
                !s.IsDeleted &&
                s.CreditsRemaining >= credits)
            .ExecuteUpdateAsync(
                s => s.SetProperty(x => x.CreditsRemaining, x => x.CreditsRemaining - credits),
                ct);

        await db.SaveChangesAsync(ct);
    }
}
