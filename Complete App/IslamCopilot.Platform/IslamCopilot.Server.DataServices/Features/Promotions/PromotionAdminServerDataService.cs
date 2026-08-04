using IslamCopilot.Common.Enums;
using IslamCopilot.Server.Data.EF;
using IslamCopilot.Server.DataServices.Services;
using IslamCopilot.ServiceContracts.Features.Promotions;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace IslamCopilot.Server.DataServices.Features.Promotions;

/// <summary>
/// Admin CRUD for promo campaigns. All writes are audited with the operator's user id.
/// </summary>
public class PromotionAdminServerDataService : IAdminPromotionService
{
    private readonly IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> _factory;
    private readonly AuditService _audit;

    public PromotionAdminServerDataService(
        IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> factory,
        AuditService audit)
    {
        _factory = factory;
        _audit = audit;
    }

    public async Task<IReadOnlyList<PromoCampaignModel>> GetCampaignsAsync(CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var campaigns = await db.PromoCampaigns
            .Where(c => !c.IsDeleted)
            .OrderByDescending(c => c.CreatedAt)
            .AsNoTracking()
            .ToListAsync(ct);

        var redemptions = await db.PromoRedemptions
            .GroupBy(r => r.CampaignId)
            .Select(g => new { CampaignId = g.Key, Count = g.Count() })
            .AsNoTracking()
            .ToListAsync(ct);

        var counts = redemptions.ToDictionary(r => r.CampaignId, r => r.Count);

        return campaigns.Select(c => Map(c, counts.GetValueOrDefault(c.Id))).ToList();
    }

    public async Task<PromoCampaignModel> CreateCampaignAsync(PromoCampaignInput input, string operatorUserId, CancellationToken ct)
    {
        Validate(input);

        await using var db = await _factory.CreateDbContextAsync(ct);

        var campaign = new PromoCampaign
        {
            Name = input.Name,
            Type = input.Type,
            CreditsAmount = input.CreditsAmount,
            PercentBonus = input.PercentBonus,
            TargetType = input.TargetType,
            TargetUserIdsJson = input.TargetType == PromoTargetType.SpecificUsers
                ? JsonSerializer.Serialize(input.TargetUserIds)
                : null,
            StartsAtUtc = input.StartsAtUtc,
            EndsAtUtc = input.EndsAtUtc,
            IsActive = input.IsActive,
            MaxRedemptionsPerUser = input.MaxRedemptionsPerUser,
            CreatedBy = operatorUserId
        };

        db.PromoCampaigns.Add(campaign);
        await db.SaveChangesAsync(ct);

        _audit.Write(operatorUserId, "admin.create-campaign", "PromoCampaign", campaign.Id, new { campaign.Name, campaign.Type });
        return Map(campaign, 0);
    }

    public async Task<PromoCampaignModel> UpdateCampaignAsync(string id, PromoCampaignInput input, string operatorUserId, CancellationToken ct)
    {
        Validate(input);

        await using var db = await _factory.CreateDbContextAsync(ct);

        var campaign = await db.PromoCampaigns
            .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted, ct)
            ?? throw new InvalidOperationException("Campaign not found.");

        campaign.Name = input.Name;
        campaign.Type = input.Type;
        campaign.CreditsAmount = input.CreditsAmount;
        campaign.PercentBonus = input.PercentBonus;
        campaign.TargetType = input.TargetType;
        campaign.TargetUserIdsJson = input.TargetType == PromoTargetType.SpecificUsers
            ? JsonSerializer.Serialize(input.TargetUserIds)
            : null;
        campaign.StartsAtUtc = input.StartsAtUtc;
        campaign.EndsAtUtc = input.EndsAtUtc;
        campaign.IsActive = input.IsActive;
        campaign.MaxRedemptionsPerUser = input.MaxRedemptionsPerUser;
        campaign.UpdatedAt = DateTime.UtcNow;
        campaign.UpdatedBy = operatorUserId;

        await db.SaveChangesAsync(ct);

        _audit.Write(operatorUserId, "admin.update-campaign", "PromoCampaign", campaign.Id, new { campaign.Name });
        return Map(campaign, 0);
    }

    public async Task DeleteCampaignAsync(string id, string operatorUserId, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var campaign = await db.PromoCampaigns
            .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted, ct);
        if (campaign is null)
            return;

        campaign.IsDeleted = true;
        campaign.UpdatedAt = DateTime.UtcNow;
        campaign.UpdatedBy = operatorUserId;
        await db.SaveChangesAsync(ct);

        _audit.Write(operatorUserId, "admin.delete-campaign", "PromoCampaign", campaign.Id);
    }

    private static void Validate(PromoCampaignInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Name))
            throw new InvalidOperationException("Campaign name is required.");
        if (input.EndsAtUtc <= input.StartsAtUtc)
            throw new InvalidOperationException("EndsAtUtc must be after StartsAtUtc.");
        if (input.Type is PromoCampaignType.CreditGrant or PromoCampaignType.CreditRefresh && input.CreditsAmount <= 0)
            throw new InvalidOperationException("CreditsAmount must be positive for this campaign type.");
        if (input.Type == PromoCampaignType.CreditPercentBonus
            && (input.PercentBonus is not { } p || p < 1 || p > 100))
            throw new InvalidOperationException("PercentBonus must be between 1 and 100.");
    }

    private static PromoCampaignModel Map(PromoCampaign c, int redemptionsCount)
    {
        List<string> targetUserIds = [];
        if (c.TargetType == PromoTargetType.SpecificUsers && !string.IsNullOrWhiteSpace(c.TargetUserIdsJson))
        {
            try { targetUserIds = JsonSerializer.Deserialize<List<string>>(c.TargetUserIdsJson) ?? []; }
            catch { targetUserIds = []; }
        }

        return new PromoCampaignModel
        {
            Id = c.Id,
            Name = c.Name,
            Type = c.Type,
            CreditsAmount = c.CreditsAmount,
            PercentBonus = c.PercentBonus,
            TargetType = c.TargetType,
            TargetUserIds = targetUserIds,
            StartsAtUtc = c.StartsAtUtc,
            EndsAtUtc = c.EndsAtUtc,
            IsActive = c.IsActive,
            MaxRedemptionsPerUser = c.MaxRedemptionsPerUser,
            RedemptionsCount = redemptionsCount
        };
    }
}
