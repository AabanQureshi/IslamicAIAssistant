using IslamCopilot.ServiceContracts.Features.Promotions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace IslamCopilot.Server.DataServices.Controllers.Admin;

[Authorize(Policy = "Admin")]
[ApiController]
[Route("api/admin/promotions")]
public class PromotionsController : ControllerBase
{
    private readonly IAdminPromotionService _service;

    public PromotionsController(IAdminPromotionService service)
    {
        _service = service;
    }

    private string OperatorId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PromoCampaignModel>>> Get(CancellationToken ct)
        => Ok(await _service.GetCampaignsAsync(ct));

    [HttpPost]
    public async Task<ActionResult<PromoCampaignModel>> Create([FromBody] PromoCampaignInput input, CancellationToken ct)
        => Ok(await _service.CreateCampaignAsync(input, OperatorId, ct));

    [HttpPut("{id}")]
    public async Task<ActionResult<PromoCampaignModel>> Update(string id, [FromBody] PromoCampaignInput input, CancellationToken ct)
        => Ok(await _service.UpdateCampaignAsync(id, input, OperatorId, ct));

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct)
    {
        await _service.DeleteCampaignAsync(id, OperatorId, ct);
        return NoContent();
    }
}
