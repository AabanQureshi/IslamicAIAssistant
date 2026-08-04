using IslamCopilot.ServiceContracts.Features.Subscription;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace IslamCopilot.Server.DataServices.Controllers.Subscription;

[Authorize]
[ApiController]
[Route("api/subscription")]
public class SubscriptionController : ControllerBase
{
    private readonly ISubscriptionDataService _service;

    public SubscriptionController(ISubscriptionDataService service)
    {
        _service = service;
    }

    [AllowAnonymous]
    [HttpGet("plans")]
    public async Task<ActionResult<IReadOnlyList<PlanModel>>> GetPlans(CancellationToken ct)
        => Ok(await _service.GetPlansAsync(ct));

    [HttpGet("current")]
    public async Task<ActionResult<SubscriptionModel>> GetCurrent(CancellationToken ct)
        => Ok(await _service.GetSubscriptionAsync(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty, ct));

    [HttpGet("usage")]
    public async Task<ActionResult<IReadOnlyList<UsageLedgerModel>>> GetUsage([FromQuery] int take = 50, CancellationToken ct = default)
        => Ok(await _service.GetUsageAsync(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty, take, ct));
}
