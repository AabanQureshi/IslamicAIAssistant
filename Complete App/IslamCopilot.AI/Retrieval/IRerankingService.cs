using IslamCopilot.AI.Models.DTOs;

namespace IslamCopilot.AI.Retrieval;

public interface IRerankingService
{
    Task<List<EmbeddingRetrievalContent>> RerankAsync(
        string query,
        List<EmbeddingRetrievalContent> chunks,
        CancellationToken cancellationToken = default);
}
