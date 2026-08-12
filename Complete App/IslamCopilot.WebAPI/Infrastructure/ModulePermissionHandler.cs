using IslamCopilot.Server.Data.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace IslamCopilot.WebAPI.Infrastructure;

/// <summary>
/// DB-checking authorization for module permissions. Checking the grant row at
/// authorization time (rather than trusting the role claim) means a revoked permission can
/// never keep a JWT alive past its natural expiry for a module it no longer allows.
/// </summary>
public class ModulePermissionHandler : AuthorizationHandler<ModulePermissionRequirement>
{
    private readonly IDbContextFactory<IslamCopilotDbContext> _factory;

    public ModulePermissionHandler(IDbContextFactory<IslamCopilotDbContext> factory)
    {
        _factory = factory;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ModulePermissionRequirement requirement)
    {
        var roles = context.User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
        if (roles.Count == 0)
            return;

        if (roles.Contains("Admin"))
        {
            context.Succeed(requirement);
            return;
        }

        await using var db = await _factory.CreateDbContextAsync();

        var granted = await db.RolePermissions
            .AnyAsync(r =>
                !r.IsDeleted &&
                r.Permission == requirement.Permission &&
                roles.Contains(r.RoleName));

        if (granted)
            context.Succeed(requirement);
    }
}