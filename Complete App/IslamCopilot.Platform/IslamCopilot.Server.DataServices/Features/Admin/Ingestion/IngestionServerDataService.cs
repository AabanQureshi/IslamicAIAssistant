using IslamCopilot.AI.Models.Enums;
using IslamCopilot.ServiceContracts.Features.Admin.Ingestion;
using Microsoft.Extensions.Logging;

namespace IslamCopilot.Server.DataServices.Features.Admin.Ingestion;

/// <summary>
/// Triggers embedding ingestion as a background job so the HTTP request returns
/// immediately. The job is handed to the hosted worker (IngestionBackgroundService),
/// which runs it in its own DI scope — not as a Task.Run against the request-scoped
/// IIngestionService, which would be disposed the moment the response ends and the job
/// would silently die after the endpoint already reported success.
/// </summary>
public class IngestionServerDataService : IIngestionDataService
{
    private readonly IngestionJobQueue _queue;
    private readonly ILogger<IngestionServerDataService> _logger;

    public IngestionServerDataService(IngestionJobQueue queue, ILogger<IngestionServerDataService> logger)
    {
        _queue = queue;
        _logger = logger;
    }

    public Task<IngestionResult> TriggerAsync(IngestionRequest request, CancellationToken ct)
    {
        var types = ParseSourceTypes(request.SourceTypes);

        // Hand off to the hosted worker — the request or a fire-and-forget task must never
        // drive ingestion, because both are tied to the request scope.
        _queue.Enqueue(new IngestionJob(types, request.CleanupChainReferences));

        var label = types is null ? "all source types" : string.Join(", ", types.Select(t => t.ToString()));
        return Task.FromResult(new IngestionResult
        {
            Started = true,
            Message = $"Ingestion started for {label}."
        });
    }

    private static List<EmbeddingSourceType>? ParseSourceTypes(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        return raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => Enum.Parse<EmbeddingSourceType>(s, ignoreCase: true))
            .ToList();
    }
}
