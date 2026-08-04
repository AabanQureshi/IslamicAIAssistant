using IslamCopilot.Server.Data.EF;
using IslamCopilot.ServiceContracts.Features.Promotions;
using Microsoft.EntityFrameworkCore;

namespace IslamCopilot.WebAPI.Infrastructure;

/// <summary>
/// Daily worker that applies CreditRefresh campaigns to eligible users.
/// Launches campaigns with no code changes — admin just creates one with dates.
/// </summary>
public class PromoCampaignWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PromoCampaignWorker> _logger;

    public PromoCampaignWorker(IServiceScopeFactory scopeFactory, ILogger<PromoCampaignWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunRefreshPassAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Promo refresh pass failed (non-fatal)");
            }

            // Daily: run soon after startup, then every 24h.
            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }

    private async Task RunRefreshPassAsync(CancellationToken ct)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext>>()
            .CreateDbContext();
        var promotions = scope.ServiceProvider.GetRequiredService<IPromotionService>();

        var now = DateTime.UtcNow;
        var refreshTargets = await db.Subscriptions
            .Where(s =>
                !s.IsDeleted &&
                s.Status == IslamCopilot.Common.Enums.SubscriptionStatus.Active &&
                db.PromoCampaigns.Any(c =>
                    c.IsActive &&
                    c.Type == IslamCopilot.Common.Enums.PromoCampaignType.CreditRefresh &&
                    c.StartsAtUtc <= now && c.EndsAtUtc >= now &&
                    !c.IsDeleted &&
                    !db.PromoRedemptions.Any(r => r.CampaignId == c.Id && r.UserId == s.UserId)))
            .Select(s => s.UserId)
            .Distinct()
            .AsNoTracking()
            .ToListAsync(ct);

        foreach (var userId in refreshTargets)
        {
            await promotions.ApplyToUserAsync(userId, isNewUser: false, ct);
        }

        if (refreshTargets.Count > 0)
            _logger.LogInformation("Promo refresh pass applied to {Count} users", refreshTargets.Count);

        await db.DisposeAsync();
    }
}
