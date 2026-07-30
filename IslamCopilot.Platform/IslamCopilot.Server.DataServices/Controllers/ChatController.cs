using IslamCopilot.Core.ChatClients;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace IslamCopilot.Server.DataServices.Controllers;

[ApiController]
[Route("api/chat")]
public class ChatController : ControllerBase
{
    private readonly QueryUnderstandingEngine _queryEngine;
    private global::IslamCopilot.Core.Planner.Planner _planner;
    private readonly ChatClient _chatClient;

    public ChatController(
        QueryUnderstandingEngine queryEngine,
        global::IslamCopilot.Core.Planner.Planner planner,
        ChatClient chatClient)
    {
        _queryEngine = queryEngine;
        _planner = planner;
        _chatClient = chatClient;
    }

    /// <summary>
    /// Send a chat message and get a streaming response.
    /// </summary>
    [HttpPost("{conversationId:guid}")]
    public async Task Chat(
        Guid conversationId,
        [FromBody] ChatRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
        {
            HttpContext.Response.StatusCode = 400;
            await HttpContext.Response.WriteAsJsonAsync(new { error = "Message is required" }, cancellationToken);
            return;
        }

        // Phase 0: Understand the query
        var result = await _queryEngine.UnderstandQueryAsync(request.Message, cancellationToken);

        // Pipeline: Estimate → Select Strategy → Execute → Assemble
        var (context, telemetry, statusMessage) = await _planner.ExecutePlanAsync(result, cancellationToken);

        // Stream the response from the LLM
        Response.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers.Connection = "keep-alive";

        if (statusMessage is not null)
        {
            await Response.WriteAsync($"data: {{\"type\":\"status\",\"message\":\"{statusMessage}\"}}\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }

        await _chatClient.GenerateStreamingResponseAsync(context, result.Operation, Response.Body, cancellationToken);
    }

    /// <summary>
    /// Send a chat message and get a complete response (non-streaming).
    /// </summary>
    [HttpPost("{conversationId:guid}/complete")]
    public async Task<ActionResult<ChatResponse>> ChatComplete(
        Guid conversationId,
        [FromBody] ChatRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
            return BadRequest(new { error = "Message is required" });

        var result = await _queryEngine.UnderstandQueryAsync(request.Message, cancellationToken);
        var (context, telemetry, _) = await _planner.ExecutePlanAsync(result, cancellationToken);

        using var memoryStream = new MemoryStream();
        await _chatClient.GenerateStreamingResponseAsync(context, result.Operation, memoryStream, cancellationToken);
        memoryStream.Position = 0;
        var response = await new StreamReader(memoryStream).ReadToEndAsync(cancellationToken);

        return Ok(new ChatResponse
        {
            Response = response,
            Intent = result.Intent.ToString(),
            Operation = result.Operation.ToString(),
            Telemetry = telemetry.ToString()
        });
    }
}

public class ChatRequest
{
    public string Message { get; set; } = string.Empty;
}

public class ChatResponse
{
    public string Response { get; set; } = string.Empty;
    public string Intent { get; set; } = string.Empty;
    public string Operation { get; set; } = string.Empty;
    public string Telemetry { get; set; } = string.Empty;
}