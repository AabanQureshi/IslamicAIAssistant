using IslamCopilot.ServiceContracts.Features.AI.Chat;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Text.Json;

namespace IslamCopilot.Server.DataServices.Controllers.AI;

[ApiController]
[Authorize(Policy = "Premium")]
[EnableRateLimiting("ai")]
[Route("api/ai/chat")]
public class AiChatController : ControllerBase
{
    private readonly IAiChatDataService _chat;

    public AiChatController(IAiChatDataService chat)
    {
        _chat = chat;
    }

    /// <summary>
    /// Streams a chat turn over Server-Sent Events. Event names: status, token, done.
    /// </summary>
    [HttpPost]
    public async Task Stream([FromBody] AiChatRequest request)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                     ?? "anonymous";

        Response.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers.Connection = "keep-alive";

        var ct = HttpContext.RequestAborted;

        try
        {
            await foreach (var evt in _chat.StreamChatAsync(request, userId, ct))
            {
                switch (evt)
                {
                    case AiChatStatusEvent status:
                        await WriteSse("status", JsonSerializer.Serialize(status), ct);
                        break;
                    case AiChatTokenEvent token:
                        await WriteSse("token", JsonSerializer.Serialize(new { text = token.Text }), ct);
                        break;
                    case AiChatDoneEvent done:
                        await WriteSse("done", JsonSerializer.Serialize(done), ct);
                        break;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Client disconnected — nothing to signal back.
        }
        catch (Exception ex)
        {
            // Emit an error frame so the client does not hang waiting for 'done'.
            await WriteSse("error", JsonSerializer.Serialize(new { message = ex.Message }), ct);
        }
    }

    /// <summary>
    /// Lists the caller's chat sessions (newest first, paginated) so clients can render
    /// a chat-history rail. Mirrors the in-process contract used by the WebPortal.
    /// </summary>
    [HttpGet("sessions")]
    [ProducesResponseType(typeof(IReadOnlyList<AiChatSessionSummary>), 200)]
    public async Task<IActionResult> Sessions([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                     ?? "anonymous";
        var result = await _chat.ListSessionsAsync(userId, page, pageSize, HttpContext.RequestAborted);
        return Ok(result);
    }

    private async Task WriteSse(string eventName, string data, CancellationToken ct)
    {
        var frame = System.Text.Encoding.UTF8.GetBytes($"event: {eventName}\ndata: {data}\n\n");
        await Response.Body.WriteAsync(frame, ct);
        await Response.Body.FlushAsync(ct);
    }
}
