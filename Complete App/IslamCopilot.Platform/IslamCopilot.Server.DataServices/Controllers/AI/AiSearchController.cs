using IslamCopilot.ServiceContracts.Features.AI.Search;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace IslamCopilot.Server.DataServices.Controllers.AI;

[ApiController]
[Authorize(Policy = "Premium")]
[EnableRateLimiting("ai")]
[Route("api/ai/search")]
public class AiSearchController : ControllerBase
{
    private readonly IAiSearchDataService _search;

    public AiSearchController(IAiSearchDataService search)
    {
        _search = search;
    }

    [HttpPost]
    public async Task<ActionResult<AiSearchResponse>> Search([FromBody] AiSearchRequest request, CancellationToken ct)
        => Ok(await _search.SearchAsync(request, ct));
}
