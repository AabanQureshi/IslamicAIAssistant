using Microsoft.AspNetCore.Authorization;

namespace IslamCopilot.WebPortal.Infrastructure;

/// <summary>
/// Grants access to a module guarded by a permission: the caller must belong to a role
/// that holds the permission in RolePermission, or be an Admin (implicit all). Backed by
/// a DB check in ModulePermissionHandler, so permission edits apply without a claim refresh.
/// </summary>
public class ModulePermissionRequirement : IAuthorizationRequirement
{
    public string Permission { get; }
    public ModulePermissionRequirement(string permission) => Permission = permission;
}