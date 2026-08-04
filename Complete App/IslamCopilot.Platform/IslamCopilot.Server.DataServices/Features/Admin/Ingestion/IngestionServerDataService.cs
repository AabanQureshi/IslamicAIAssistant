using IslamCopilot.AI.Ingestion;
using IslamCopilot.AI.Models.Enums;
using IslamCopilot.ServiceContracts.Features.Admin.Ingestion;
using Microsoft.Extensions.Logging;

namespace IslamCopilot.Server.DataServices.Features.Admin.Ingestion;

/// <summary>
/// Triggers embedding ingestion as a fire-and-forget background task so the HTTP
/// request returns immediately. Source types parsed from a comma-separated string.
/// </summary>
public class IngestionServerDataService : IIngestionDataService
{
    private readonly IIngestionService _ingestion;
    private readonly ILogger<IngestionServerDataService> _logger;

    public IngestionServerDataService(IIngestionService ingestion, ILogger<IngestionServerDataService> logger)
    {
        _ingestion = ingestion;
        _logger = logger;
    }

    public Task<IngestionResult> TriggerAsync(IngestionRequest request, CancellationToken ct)
    {
        var types = ParseSourceTypes(request.SourceTypes);

        // Fire-and-forget with a fresh token — the request token dies when the response ends.
        _ = Task.Run(async () =>
        {
            try
            {
                if (request.CleanupChainReferences)
                    await _ingestion.CleanupChainReferenceEmbeddingsAsync(CancellationToken.None);

                await _ingestion.RunAsync(types, CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Background ingestion job failed");
            }
        });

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
