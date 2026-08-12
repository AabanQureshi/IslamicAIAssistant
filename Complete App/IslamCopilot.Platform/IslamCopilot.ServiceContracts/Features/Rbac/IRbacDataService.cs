namespace IslamCopilot.ServiceContracts.Features.Rbac;

public interface IRbacDataService
{
    /// <summary>All Identity roles with their effective permission set.</summary>
    Task<IReadOnlyList<RoleModel>> ListRolesAsync(CancellationToken ct);

    /// <summary>Replace a role's permission set (soft-delete old grants, re-add). Audited.</summary>
    Task SetRolePermissionsAsync(string roleName, IReadOnlyList<string> permissions, string operatorId, CancellationToken ct);

    /// <summary>Effective permissions for a user (drives the admin sidebar filter). Admin = all.</summary>
    Task<IReadOnlyList<string>> GetMyPermissionsAsync(string userId, CancellationToken ct);
}