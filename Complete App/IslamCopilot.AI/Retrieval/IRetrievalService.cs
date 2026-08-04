using IslamCopilot.AI.Models.DTOs;
using IslamCopilot.AI.Models.Enums;

namespace IslamCopilot.AI.Retrieval;

public interface IRetrievalService
{
    Task<long?> FindAliasesAsync(string query, EmbeddingSourceType sourceType, CancellationToken cancellationToken = default);

    Task<List<EmbeddingRetrievalContent>> SemanticSearchAsync(
        string query, EmbeddingSourceType sourceType, int maxResults = 0, CancellationToken cancellationToken = default);

    Task<List<EmbeddingRetrievalContent>> SemanticSearchAsync(
        string query, EmbeddingSourceType sourceType, float[] queryVector, int maxResults = 0, CancellationToken cancellationToken = default);

    Task<int> CountWithinThresholdAsync(string query, EmbeddingSourceType sourceType, CancellationToken cancellationToken = default);

    Task<int> CountWithinThresholdAsync(string query, EmbeddingSourceType sourceType, float[] queryVector, CancellationToken cancellationToken = default);
}
