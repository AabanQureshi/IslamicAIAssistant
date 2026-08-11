using IslamCopilot.Server.Data;
using IslamCopilot.Server.Data.EF;
using IslamCopilot.Server.DataServices.Services;
using IslamCopilot.ServiceContracts.Features.Rbac;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IslamCopilot.Server.DataServices.Features.Rbac;

/// <summary>
/// Dynamic RBAC: role -> module-permission grants, and per-user effective permission
/// resolution. Grants are DB-checked at authorization time so a permission change takes
/// effect immediately for both the portal cookie and the API JWT (no claim refresh needed).
/// </summary>
public class RbacServerDataService : IRbacDataService
{
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> _factory;
    private readonly AuditService _audit;

    public RbacServerDataService(
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager,
        IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> factory,
        AuditService audit)
    {
        _roleManager = roleManager;
        _userManager = userManager;
        _factory = factory;
        _audit = audit;
    }

    public async Task<IReadOnlyList<RoleModel>> ListRolesAsync(CancellationToken ct)
    {
        var roles = await _roleManager.Roles.OrderBy(r => r.Name).ToListAsync(ct);

        await using var db = await _factory.CreateDbContextAsync(ct);
        var permsByRole = await db.RolePermissions
            .AsNoTracking()
            .Where(r => !r.IsDeleted)
            .GroupBy(r => r.RoleName)
            .Select(g => new { g.Key, Perms = g.Select(x => x.Permission).Distinct().ToList() })
            .ToDictionaryAsync(x => x.Key, x => x.Perms, ct);

        return roles
            .Select(r => new RoleModel { Name = r.Name ?? string.Empty, Permissions = permsByRole.GetValueOrDefault(r.Name ?? string.Empty) ?? [] })
            .ToList();
    }

    public async Task SetRolePermissionsAsync(string roleName, IReadOnlyList<string> permissions, string operatorId, CancellationToken ct)
    {
        if (!await _roleManager.RoleExistsAsync(roleName))
            throw new InvalidOperationException($"Role '{roleName}' does not exist.");

        await using var db = await _factory.CreateDbContextAsync(ct);

        var existing = await db.RolePermissions
            .Where(r => r.RoleName == roleName && !r.IsDeleted)
            .ToListAsync(ct);
        foreach (var grant in existing)
        {
            grant.IsDeleted = true;
            grant.UpdatedAt = DateTime.UtcNow;
            grant.UpdatedBy = operatorId;
        }

        foreach (var permission in (permissions ?? []).Distinct())
        {
            db.RolePermissions.Add(new RolePermission
            {
                RoleName = roleName,
                Permission = permission,
                CreatedBy = operatorId,
                UpdatedBy = operatorId
            });
        }

        await db.SaveChangesAsync(ct);
        _audit.Write(operatorId, "admin.set-role-permissions", "Role", roleName, new { permissions });
    }

    public async Task<IReadOnlyList<string>> GetMyPermissionsAsync(string userId, CancellationToken ct)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return [];

        var roles = (await _userManager.GetRolesAsync(user)).ToList();
        if (roles.Count == 0)
            return [];

        // Admin implicitly holds every permission, independent of grant rows.
        if (roles.Contains("Admin"))
            return PermissionCatalog.All;

        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.RolePermissions
            .AsNoTracking()
            .Where(r => !r.IsDeleted && roles.Contains(r.RoleName))
            .Select(r => r.Permission)
            .Distinct()
            .ToListAsync(ct);
    }
}