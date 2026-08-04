namespace IslamCopilot.ServiceContracts.Features.Admin.Ingestion;

public interface IIngestionDataService
{
    /// <summary>Queues an embedding job. Returns immediately — the job runs in the background.</summary>
    Task<IngestionResult> TriggerAsync(IngestionRequest request, CancellationToken ct);
}
