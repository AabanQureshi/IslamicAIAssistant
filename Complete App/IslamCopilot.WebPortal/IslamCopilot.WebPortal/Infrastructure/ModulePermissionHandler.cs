using IslamCopilot.Server.Data.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace IslamCopilot.WebPortal.Infrastructure;

/// <summary>
/// DB-checking authorization for module permissions, so a permission grant/revoke takes
/// effect immediately for the portal cookie path (which otherwise caches role claims for
/// ~30 min). Mirrors the WebAPI handler so DataServices controllers hosted by the portal
/// enforce the same policy.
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

        // Admin implicitly holds every permission, independent of grant rows.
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