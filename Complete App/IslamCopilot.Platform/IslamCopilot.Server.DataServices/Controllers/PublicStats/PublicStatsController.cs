using IslamCopilot.ServiceContracts.Features.PublicStats;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IslamCopilot.Server.DataServices.Controllers.PublicStats;

[AllowAnonymous]
[ApiController]
[Route("api/stats")]
public class PublicStatsController : ControllerBase
{
    private readonly IPublicStatsService _service;

    public PublicStatsController(IPublicStatsService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<PublicStatsModel>> Get(CancellationToken ct)
        => Ok(await _service.GetAsync(ct));
}
