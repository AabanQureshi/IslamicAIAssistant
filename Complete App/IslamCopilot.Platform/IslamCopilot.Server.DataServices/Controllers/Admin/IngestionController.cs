using IslamCopilot.ServiceContracts.Features.Admin.Ingestion;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IslamCopilot.Server.DataServices.Controllers.Admin;

[Authorize(Policy = "Admin")]
[ApiController]
[Route("api/admin/ingestion")]
public class IngestionController : ControllerBase
{
    private readonly IIngestionDataService _service;

    public IngestionController(IIngestionDataService service)
    {
        _service = service;
    }

    [HttpPost("trigger")]
    public async Task<ActionResult<IngestionResult>> Trigger([FromBody] IngestionRequest request, CancellationToken ct)
        => Ok(await _service.TriggerAsync(request, ct));
}
