using IslamCopilot.ServiceContracts.Features.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace IslamCopilot.Server.DataServices.Controllers.Admin;

[Authorize(Policy = "Admin")]
[ApiController]
[Route("api/admin")]
public class AdminController : ControllerBase
{
    private readonly IAdminDataService _admin;

    public AdminController(IAdminDataService admin)
    {
        _admin = admin;
    }

    private string OperatorId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    // ── Users ──
    [HttpGet("users")]
    public async Task<ActionResult<IReadOnlyList<AdminUserModel>>> ListUsers([FromQuery] AdminUserFilter filter, CancellationToken ct)
        => Ok(await _admin.ListUsersAsync(filter, ct));

    [HttpGet("users/{id}")]
    public async Task<ActionResult<AdminUserDetailModel>> GetUser(string id, CancellationToken ct)
    {
        var user = await _admin.GetUserAsync(id, ct);
        return user is null ? NotFound() : Ok(user);
    }

    [HttpPost("users/{id}/disable")]
    public async Task<IActionResult> DisableUser(string id, CancellationToken ct)
    {
        await _admin.DisableUserAsync(OperatorId, id, ct);
        return NoContent();
    }

    [HttpPost("users/{id}/enable")]
    public async Task<IActionResult> EnableUser(string id, CancellationToken ct)
    {
        await _admin.EnableUserAsync(OperatorId, id, ct);
        return NoContent();
    }

    [HttpPost("users/{id}/roles/{role}")]
    public async Task<IActionResult> AssignRole(string id, string role, CancellationToken ct)
    {
        await _admin.AssignRoleAsync(OperatorId, id, role, ct);
        return NoContent();
    }

    [HttpDelete("users/{id}/roles/{role}")]
    public async Task<IActionResult> RemoveRole(string id, string role, CancellationToken ct)
    {
        await _admin.RemoveRoleAsync(OperatorId, id, role, ct);
        return NoContent();
    }

    [HttpPost("users/{id}/reset-password")]
    public async Task<ActionResult<string>> ResetPassword(string id, CancellationToken ct)
        => Ok(await _admin.ResetPasswordAsync(OperatorId, id, ct));

    [HttpPost("users/{id}/credits")]
    public async Task<IActionResult> AdjustCredits(string id, [FromBody] CreditAdjustmentRequest request, CancellationToken ct)
    {
        await _admin.AdjustCreditsAsync(OperatorId, id, request, ct);
        return NoContent();
    }

    [HttpGet("users/{id}/ai-usage")]
    public async Task<ActionResult<IReadOnlyList<AiUsageModel>>> GetAiUsage(string id, [FromQuery] int days = 30, CancellationToken ct = default)
        => Ok(await _admin.GetAiUsageAsync(id, days, ct));

    // ── Audit ──
    [HttpGet("audit")]
    public async Task<ActionResult<IReadOnlyList<AuditEntryModel>>> GetAudit([FromQuery] AuditFilter filter, CancellationToken ct)
        => Ok(await _admin.GetAuditAsync(filter, ct));

    // ── Plans ──
    [HttpGet("plans")]
    public async Task<ActionResult<IReadOnlyList<PlanAdminModel>>> GetPlans(CancellationToken ct)
        => Ok(await _admin.GetPlansAsync(ct));

    [HttpPost("plans")]
    public async Task<ActionResult<PlanAdminModel>> CreatePlan([FromBody] PlanInput input, CancellationToken ct)
        => Ok(await _admin.CreatePlanAsync(input, ct));

    [HttpPut("plans/{id}")]
    public async Task<ActionResult<PlanAdminModel>> UpdatePlan(string id, [FromBody] PlanInput input, CancellationToken ct)
        => Ok(await _admin.UpdatePlanAsync(id, input, ct));

    [HttpDelete("plans/{id}")]
    public async Task<IActionResult> DeletePlan(string id, CancellationToken ct)
    {
        await _admin.DeletePlanAsync(id, ct);
        return NoContent();
    }
}
