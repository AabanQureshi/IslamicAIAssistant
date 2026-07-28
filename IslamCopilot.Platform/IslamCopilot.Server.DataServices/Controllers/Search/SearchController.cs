using IslamCopilot.Core.ChatClients;
using IslamCopilot.Core.Planner;
using Microsoft.AspNetCore.Mvc;

namespace IslamCopilot.Server.DataServices.Controllers.Search;

/// <summary>
/// Request body for the search endpoint.
/// </summary>
public class SearchRequest
{
    public string Query { get; set; } = string.Empty;

    /// <summary>
    /// Optional strategy hint. The pipeline auto-selects based on estimated result count,
    /// so this is informational only and does not override the StrategySelector.
    /// </summary>
    public string? Strategy { get; set; }
}

/// <summary>
/// API endpoint for searching the Islamic knowledge base.
/// Returns the retrieved evidence (Quran/Hadith) without generating an LLM response.
/// </summary>
[ApiController]
[Route("api/search")]
public class SearchController : ControllerBase
{
    private readonly QueryUnderstandingEngine _queryUnderstandingEngine;
    private readonly Planner _planner;

    public SearchController(
        QueryUnderstandingEngine queryUnderstandingEngine,
        Planner planner)
    {
        _queryUnderstandingEngine = queryUnderstandingEngine;
        _planner = planner;
    }

    /// <summary>
    /// POST /api/search — accept { query, strategy? } and return search results.
    ///
    /// Runs the same Planner pipeline as the chat endpoint but returns the
    /// retrieved evidence (assembled context) rather than an LLM-generated response.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Search([FromBody] SearchRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Query))
        {
            return BadRequest(new { error = "Query is required." });
        }

        try
        {
            // ── Phase 0: Query Understanding ──
            var qr = await _queryUnderstandingEngine
                .UnderstandQueryAsync(request.Query, cancellationToken)
                .ConfigureAwait(false);

            // ── Phase 1-4: Execute the Planner pipeline ──
            var (context, telemetry, statusMessage) = await _planner
                .ExecutePlanAsync(qr, cancellationToken)
                .ConfigureAwait(false);

            // ── Return the evidence + telemetry as JSON ──
            // The context string contains the assembled evidence (Quran ayahs, hadiths,
            // translations, tafsir, metadata) ready for the client to display.
            var response = new
            {
                query = request.Query,
                elaboratedQuery = qr.Retrieval.ElaboratedQuery,
                intent = qr.Intent,
                operation = qr.Operation,
                language = qr.Language,
                strategy = telemetry.StrategyName,
                statusMessage,
                telemetry = new
                {
                    telemetry.EstimateMs,
                    telemetry.StrategyMs,
                    telemetry.ExecuteMs,
                    telemetry.AssembleMs,
                    telemetry.TotalMs,
                    telemetry.StrategyName
                },
                context
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = "Search failed.", detail = ex.Message });
        }
    }
}
