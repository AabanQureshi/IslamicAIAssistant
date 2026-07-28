using IslamCopilot.Core.ChatClients;
using IslamCopilot.Core.Extensions;
using IslamCopilot.Core.Models.Enums;
using IslamCopilot.Core.Planner;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace IslamCopilot.Server.DataServices.Controllers.Chat;

/// <summary>
/// Request body for the chat endpoint.
/// </summary>
public class ChatRequest
{
    public string Query { get; set; } = string.Empty;
    public string? Language { get; set; }
}

/// <summary>
/// API endpoint for streaming AI-powered Islamic chat responses via Server-Sent Events (SSE).
/// </summary>
[ApiController]
[Route("api/chat")]
public class ChatController : ControllerBase
{
    private readonly QueryUnderstandingEngine _queryUnderstandingEngine;
    private readonly Planner _planner;
    private readonly ChatClient _chatClient;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public ChatController(
        QueryUnderstandingEngine queryUnderstandingEngine,
        Planner planner,
        ChatClient chatClient)
    {
        _queryUnderstandingEngine = queryUnderstandingEngine;
        _planner = planner;
        _chatClient = chatClient;
    }

    /// <summary>
    /// POST /api/chat — accept { query, language? } and stream the AI response as SSE.
    ///
    /// SSE event format:
    ///   data: {"type":"status","message":"..."}\n\n
    ///   data: {"type":"chunk","text":"..."}\n\n
    ///   data: {"type":"telemetry","telemetry":{...}}\n\n
    ///   data: {"type":"done"}\n\n
    /// </summary>
    [HttpPost]
    public async Task Chat([FromBody] ChatRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Query))
        {
            Response.StatusCode = 400;
            Response.ContentType = "application/json";
            await Response.WriteAsync("{\"error\":\"Query is required.\"}", cancellationToken);
            return;
        }

        // Set up SSE
        Response.ContentType = "text/event-stream";
        Response.Headers["Cache-Control"] = "no-cache";
        Response.Headers["Connection"] = "keep-alive";
        Response.Headers["X-Accel-Buffering"] = "no"; // Disable proxy buffering (nginx)

        try
        {
            // ── Phase 0: Query Understanding ──
            var qr = await _queryUnderstandingEngine
                .UnderstandQueryAsync(request.Query, cancellationToken)
                .ConfigureAwait(false);

            // Send the query understanding result to the client
            await WriteSseEventAsync(new
            {
                type = "understanding",
                intent = qr.Intent,
                operation = qr.Operation,
                language = qr.Language,
                elaboratedQuery = qr.Retrieval.ElaboratedQuery,
                entities = qr.Entities
            }, cancellationToken);

            // ── Phase 1-4: Execute the Planner pipeline ──
            var (context, telemetry, statusMessage) = await _planner
                .ExecutePlanAsync(qr, cancellationToken)
                .ConfigureAwait(false);

            // Send status preamble (e.g. "Searching 124 hadiths...")
            if (!string.IsNullOrWhiteSpace(statusMessage))
            {
                await WriteSseEventAsync(new { type = "status", message = statusMessage }, cancellationToken);
            }

            // ── Stream the LLM response ──
            // We use the ChatClient's public IChatClient directly so we can format each
            // token chunk as an SSE event (rather than writing raw text to the response stream).
            var systemPrompt = PromptCatalog.GetPrompt(qr.Operation);
            var messages = new List<ChatMessage>
            {
                new(ChatRole.System, systemPrompt),
                new(ChatRole.User, context)
            };
            var chatOptions = HelperMethods.GetChatOptions(qr.Operation);

            await foreach (var update in _chatClient.chatClient
                .GetStreamingResponseAsync(messages, options: chatOptions, cancellationToken: cancellationToken)
                .ConfigureAwait(false))
            {
                if (update.Text is null) continue;

                await WriteSseEventAsync(new { type = "chunk", text = update.Text }, cancellationToken);
            }

            // ── Send telemetry as the final event ──
            await WriteSseEventAsync(new
            {
                type = "telemetry",
                telemetry = new
                {
                    telemetry.EstimateMs,
                    telemetry.StrategyMs,
                    telemetry.ExecuteMs,
                    telemetry.AssembleMs,
                    telemetry.TotalMs,
                    telemetry.StrategyName
                }
            }, cancellationToken);

            // ── Send done event ──
            await WriteSseEventAsync(new { type = "done" }, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Client disconnected — nothing to write
        }
        catch (Exception ex)
        {
            await WriteSseEventAsync(new { type = "error", message = ex.Message }, cancellationToken);
        }
    }

    /// <summary>
    /// Writes a single SSE event to the response stream.
    /// </summary>
    private async Task WriteSseEventAsync(object data, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(data, JsonOptions);
        var sseLine = $"data: {json}\n\n";
        await Response.WriteAsync(sseLine, cancellationToken);
        await Response.Body.FlushAsync(cancellationToken);
    }
}
