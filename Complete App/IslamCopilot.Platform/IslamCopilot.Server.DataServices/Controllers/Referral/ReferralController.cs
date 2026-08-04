using IslamCopilot.ServiceContracts.Features.Referral;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace IslamCopilot.Server.DataServices.Controllers.Referral;

[Authorize]
[ApiController]
[Route("api/referral")]
public class ReferralController : ControllerBase
{
    private readonly IReferralDataService _service;

    public ReferralController(IReferralDataService service)
    {
        _service = service;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    [HttpGet("code")]
    public async Task<ActionResult<ReferralCodeModel>> GetCode(CancellationToken ct)
        => Ok(await _service.GetOrCreateCodeAsync(UserId, ct));

    [HttpPost("redeem")]
    public async Task<ActionResult<bool>> Redeem([FromBody] RedeemReferralRequest request, CancellationToken ct)
        => Ok(await _service.RedeemAsync(UserId, request.Code, ct));
}
