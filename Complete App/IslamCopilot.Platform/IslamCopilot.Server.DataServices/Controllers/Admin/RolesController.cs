using IslamCopilot.ServiceContracts.Features.Rbac;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace IslamCopilot.Server.DataServices.Controllers.Admin;

[Authorize(Policy = "Admin")]
[ApiController]
[Route("api/admin/roles")]
public class RolesController : ControllerBase
{
    private readonly IRbacDataService _rbac;

    public RolesController(IRbacDataService rbac)
    {
        _rbac = rbac;
    }

    private string OperatorId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RoleModel>>> ListRoles(CancellationToken ct)
        => Ok(await _rbac.ListRolesAsync(ct));

    [HttpPut("{roleName}/permissions")]
    public async Task<IActionResult> SetPermissions(string roleName, [FromBody] RolePermissionsInput input, CancellationToken ct)
    {
        await _rbac.SetRolePermissionsAsync(roleName, input.Permissions, OperatorId, ct);
        return NoContent();
    }
}