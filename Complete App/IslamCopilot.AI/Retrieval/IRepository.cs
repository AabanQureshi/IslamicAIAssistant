using IslamCopilot.AI.Models;
using IslamCopilot.AI.Models.DTOs;
using IslamCopilot.AI.Models.Enums;

namespace IslamCopilot.AI.Retrieval;

public interface IRepository
{
    // Hydration (post-search: raw embedding chunks → real content)
    Task<Dictionary<long, HadithContent>> HydrateHadithsAsync(List<long> hadithIds, string queryLanguage, CancellationToken cancellationToken = default);
    Task<Dictionary<long, AyahContent>> HydrateAyahsAsync(List<long> ayahIds, string queryLanguage, CancellationToken cancellationToken = default);

    // Counting (pipeline estimator — lightweight)
    Task<int> CountAyahsAsync(QueryEntities qe, CancellationToken cancellationToken = default);
    Task<int> CountHadithsAsync(QueryEntities qe, CancellationToken cancellationToken = default);

    // Data
    Task<IEnumerable<IKnowledgeContent>> GetAyahAsync(QueryEntities qe, string queryLanguage, CancellationToken cancellationToken, int maxCount = 150);
    Task<IEnumerable<IKnowledgeContent>> GetHadithAsync(QueryEntities qe, string queryLanguage, CancellationToken cancellationToken, int maxCount = 150);
    Task ApplyTranslationAsync(List<EmbeddingRetrievalContent> contents, string queryLanguage, EmbeddingSourceType sourceType, CancellationToken cancellationToken = default);

    // Metadata
    Task<Dictionary<string, object>> GetAyahMetadataAsync(QueryEntities qe, CancellationToken cancellationToken);
    Task<Dictionary<string, object>> GetBoundaryMetadataAsync(QueryEntities qe, CancellationToken cancellationToken);

    // Aliases
    Task<string> GetAliasesAsync(long id, EmbeddingSourceType sourceType, CancellationToken cancellationToken = default);

    /// <summary>
    /// Detects a hadith-book name mentioned in a free-text query (e.g. "sahih muslim",
    /// "Bukhari") by substring-matching against the small hadith-books table. Returns the
    /// canonical book name, or null. Deterministic fallback so book-scoping still works when
    /// the LLM query-understanding step fails to populate the Book entity.
    /// </summary>
    Task<string?> DetectBookNameAsync(string query, CancellationToken cancellationToken = default);
}
