using System.ComponentModel.DataAnnotations;

namespace IslamCopilot.Server.Data.EF;

/// <summary>
/// Dynamic RBAC grant: role -> module permission (DB-checked at authorization time, so the
/// portal cookie's stale claims never gate a permission that was revoked mid-session).
/// Admin role is seeded with every permission.
/// </summary>
public class RolePermission : AuditEntityBase
{
    [Key]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [MaxLength(50)]
    public string RoleName { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Permission { get; set; } = string.Empty;
}