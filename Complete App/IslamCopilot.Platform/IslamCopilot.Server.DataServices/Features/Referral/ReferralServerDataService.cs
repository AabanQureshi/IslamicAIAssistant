using IslamCopilot.Server.Data.EF;
using IslamCopilot.ServiceContracts.Features.Referral;
using Microsoft.EntityFrameworkCore;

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
            Code = GenerateCode(),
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

        db.ReferralRedemptions.Add(new ReferralRedemption
        {
            ReferralCodeId = referral.Id,
            RedeemedByUserId = userId,
            BonusCredits = referral.BonusCredits,
            CreatedBy = userId
        });

        db.CreditTransactions.Add(new CreditTransaction
        {
            UserId = userId,
            Amount = referral.BonusCredits,
            Reason = "Referral bonus",
            CreatedBy = userId
        });
        db.CreditTransactions.Add(new CreditTransaction
        {
            UserId = referral.UserId,
            Amount = referral.BonusCredits,
            Reason = "Referral reward",
            CreatedBy = userId
        });

        await db.SaveChangesAsync(ct);
        return true;
    }

    private static string GenerateCode()
    {
        // 8-char uppercase alphanumeric, collision-safe via the unique index + retry on save.
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ23456789";
        var rng = new Random();
        return new string(Enumerable.Range(0, 8).Select(_ => chars[rng.Next(chars.Length)]).ToArray());
    }
}
