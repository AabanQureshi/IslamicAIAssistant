using IslamCopilot.ServiceContracts.Features.Rbac;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace IslamCopilot.Server.DataServices.Controllers;

/// <summary>
/// Authenticated-user endpoints: resolved effective permissions for the caller, used to
/// filter the admin sidebar to the modules they may actually open.
/// </summary>
[Authorize]
[ApiController]
[Route("api/me")]
public class PermissionsController : ControllerBase
{
    private readonly IRbacDataService _rbac;

    public PermissionsController(IRbacDataService rbac)
    {
        _rbac = rbac;
    }

    [HttpGet("permissions")]
    public async Task<ActionResult<IReadOnlyList<string>>> GetPermissions(CancellationToken ct)
        => Ok(await _rbac.GetMyPermissionsAsync(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty, ct));
}