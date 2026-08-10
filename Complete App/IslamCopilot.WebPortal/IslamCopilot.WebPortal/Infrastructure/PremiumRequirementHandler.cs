using IslamCopilot.Common.Enums;
using IslamCopilot.Server.Data.Data;
using IslamCopilot.Server.DataServices.Features.AI.Chat;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace IslamCopilot.WebPortal.Infrastructure;

public class PremiumRequirementHandler : AuthorizationHandler<PremiumRequirement>
{
    private readonly IDbContextFactory<IslamCopilotDbContext> _factory;
    private readonly AiCreditsOptions _credits;

    public PremiumRequirementHandler(
        IDbContextFactory<IslamCopilotDbContext> factory,
        AiCreditsOptions credits)
    {
        _factory = factory;
        _credits = credits;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PremiumRequirement requirement)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return;

        // Unlimited-usage event (AiCredits:Unlimited): the premium gate is always open.
        if (_credits.Unlimited)
        {
            context.Succeed(requirement);
            return;
        }

        await using var db = await _factory.CreateDbContextAsync();

        var active = await db.Subscriptions
            .AnyAsync(s =>
                s.UserId == userId &&
                s.Status == SubscriptionStatus.Active &&
                !s.IsDeleted &&
                s.CreditsRemaining > 0);

        if (active)
            context.Succeed(requirement);
    }
}
