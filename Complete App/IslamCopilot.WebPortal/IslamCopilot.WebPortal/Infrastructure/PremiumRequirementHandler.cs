using IslamCopilot.Common.Enums;
using IslamCopilot.Server.Data.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace IslamCopilot.WebPortal.Infrastructure;

public class PremiumRequirementHandler : AuthorizationHandler<PremiumRequirement>
{
    private readonly IDbContextFactory<IslamCopilotDbContext> _factory;

    public PremiumRequirementHandler(IDbContextFactory<IslamCopilotDbContext> factory)
    {
        _factory = factory;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PremiumRequirement requirement)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return;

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
