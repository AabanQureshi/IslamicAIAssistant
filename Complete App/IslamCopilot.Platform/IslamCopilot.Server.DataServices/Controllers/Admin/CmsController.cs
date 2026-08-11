using IslamCopilot.ServiceContracts.Features.Cms;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace IslamCopilot.Server.DataServices.Controllers.Admin;

[Authorize(Policy = "Admin")]
[ApiController]
[Route("api/admin/cms")]
public class CmsController : ControllerBase
{
    private readonly ICmsDataService _cms;

    public CmsController(ICmsDataService cms)
    {
        _cms = cms;
    }

    private string OperatorId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    [HttpGet("{key}")]
    public async Task<ActionResult<SitePageModel>> GetEditorPage(string key, CancellationToken ct)
    {
        var page = await _cms.GetEditorPageAsync(key, ct);
        return page is null ? NotFound() : Ok(page);
    }

    [HttpPut("{key}")]
    public async Task<ActionResult<SitePageModel>> SavePage(string key, [FromBody] PageInput input, CancellationToken ct)
    {
        input.Key = key;
        return Ok(await _cms.SavePageAsync(input, OperatorId, ct));
    }
}