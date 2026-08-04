using IslamCopilot.ServiceContracts.Features.UserContent;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace IslamCopilot.Server.DataServices.Controllers.UserContent;

[Authorize]
[ApiController]
[Route("api/user")]
public class UserContentController : ControllerBase
{
    private readonly IUserContentDataService _service;

    public UserContentController(IUserContentDataService service)
    {
        _service = service;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    // ── Bookmarks ──
    [HttpGet("bookmarks")]
    public async Task<ActionResult<IReadOnlyList<BookmarkModel>>> GetBookmarks(CancellationToken ct)
        => Ok(await _service.GetBookmarksAsync(UserId, ct));

    [HttpPost("bookmarks")]
    public async Task<ActionResult<BookmarkModel>> AddBookmark([FromBody] BookmarkRequest request, CancellationToken ct)
        => Ok(await _service.AddBookmarkAsync(UserId, request, ct));

    [HttpDelete("bookmarks/{id}")]
    public async Task<IActionResult> DeleteBookmark(string id, CancellationToken ct)
    {
        await _service.DeleteBookmarkAsync(UserId, id, ct);
        return NoContent();
    }

    // ── Favorites ──
    [HttpGet("favorites")]
    public async Task<ActionResult<IReadOnlyList<FavoriteModel>>> GetFavorites(CancellationToken ct)
        => Ok(await _service.GetFavoritesAsync(UserId, ct));

    [HttpPost("favorites")]
    public async Task<ActionResult<FavoriteModel>> AddFavorite([FromBody] FavoriteRequest request, CancellationToken ct)
        => Ok(await _service.AddFavoriteAsync(UserId, request, ct));

    [HttpDelete("favorites/{id}")]
    public async Task<IActionResult> DeleteFavorite(string id, CancellationToken ct)
    {
        await _service.DeleteFavoriteAsync(UserId, id, ct);
        return NoContent();
    }

    // ── Reading progress ──
    [HttpGet("progress")]
    public async Task<ActionResult<IReadOnlyList<ReadingProgressModel>>> GetProgress(CancellationToken ct)
        => Ok(await _service.GetReadingProgressAsync(UserId, ct));

    [HttpPut("progress")]
    public async Task<ActionResult<ReadingProgressModel>> UpsertProgress([FromBody] ReadingProgressRequest request, CancellationToken ct)
        => Ok(await _service.UpsertReadingProgressAsync(UserId, request, ct));

    // ── Feedback ──
    [HttpPost("feedback")]
    public async Task<IActionResult> SubmitFeedback([FromBody] FeedbackRequest request, CancellationToken ct)
    {
        await _service.SubmitFeedbackAsync(UserId, request, ct);
        return NoContent();
    }
}
