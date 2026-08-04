using IslamCopilot.AI.Models.Enums;

namespace IslamCopilot.AI.Ingestion;

public interface IIngestionService
{
    Task RunAsync(
        IEnumerable<EmbeddingSourceType>? sourceTypes = null,
        CancellationToken cancellationToken = default);

    Task CleanupChainReferenceEmbeddingsAsync(CancellationToken cancellationToken = default);
}
