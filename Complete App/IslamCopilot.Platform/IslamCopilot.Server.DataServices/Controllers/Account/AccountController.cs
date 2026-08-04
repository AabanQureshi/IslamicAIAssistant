using IslamCopilot.ServiceContracts.Features.Account;
using IslamCopilot.ServiceContracts.Features.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace IslamCopilot.Server.DataServices.Controllers.Account;

[Authorize]
[ApiController]
[Route("api/account")]
public class AccountController : ControllerBase
{
    private readonly IAccountDataService _account;

    public AccountController(IAccountDataService account)
    {
        _account = account;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    [HttpGet("profile")]
    public async Task<ActionResult<AccountProfileModel>> Profile(CancellationToken ct)
        => Ok(await _account.GetProfileAsync(UserId, ct));

    [HttpPost("change-email")]
    public async Task<IActionResult> ChangeEmail([FromBody] ChangeEmailRequest request, CancellationToken ct)
    {
        await _account.ChangeEmailAsync(UserId, request.NewEmail, ct);
        return NoContent();
    }

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        await _account.ChangePasswordAsync(UserId, request.CurrentPassword, request.NewPassword, ct);
        return NoContent();
    }

    [HttpPost("delete")]
    public async Task<IActionResult> Delete([FromBody] DeleteAccountRequest request, CancellationToken ct)
    {
        await _account.DeleteAccountAsync(UserId, request.Password, ct);
        return NoContent();
    }

    [HttpGet("usage")]
    public async Task<ActionResult<UsageSummaryModel>> Usage(CancellationToken ct)
        => Ok(await _account.GetUsageSummaryAsync(UserId, ct));

    [HttpGet("preferences")]
    public async Task<ActionResult<UserPreferencesModel>> GetPreferences(CancellationToken ct)
        => Ok(await _account.GetPreferencesAsync(UserId, ct));

    [HttpPut("preferences")]
    public async Task<ActionResult<UserPreferencesModel>> UpdatePreferences([FromBody] UserPreferencesInput input, CancellationToken ct)
        => Ok(await _account.UpdatePreferencesAsync(UserId, input, ct));
}
