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

    /// <summary>
    /// Book-scoped semantic search — restricts the candidate embeddings to hadiths from a
    /// single book (e.g. "Sahih Muslim"). When a query names a book, scoping prevents the
    /// volume from exploding into the Structured (aggregate-only) strategy.
    /// </summary>
    Task<List<EmbeddingRetrievalContent>> SemanticSearchAsync(
        string query, string bookFilter, EmbeddingSourceType sourceType, int maxResults = 0, CancellationToken cancellationToken = default);

    Task<int> CountWithinThresholdAsync(string query, EmbeddingSourceType sourceType, CancellationToken cancellationToken = default);

    Task<int> CountWithinThresholdAsync(string query, EmbeddingSourceType sourceType, float[] queryVector, CancellationToken cancellationToken = default);

    /// <summary>Book-scoped count — candidate embeddings restricted to a single hadith book.</summary>
    Task<int> CountWithinThresholdAsync(string query, string bookFilter, EmbeddingSourceType sourceType, CancellationToken cancellationToken = default);
}
