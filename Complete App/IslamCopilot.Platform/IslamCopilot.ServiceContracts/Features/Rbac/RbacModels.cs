namespace IslamCopilot.ServiceContracts.Features.Rbac;

/// <summary>An Identity role plus its effective module-permission set.</summary>
public class RoleModel
{
    public string Name { get; set; } = string.Empty;
    public List<string> Permissions { get; set; } = [];
}

public class RolePermissionsInput
{
    public List<string> Permissions { get; set; } = [];
}