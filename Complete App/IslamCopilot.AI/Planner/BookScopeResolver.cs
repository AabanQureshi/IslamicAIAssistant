using IslamCopilot.AI.Models.Enums;
using IslamCopilot.AI.Retrieval;

namespace IslamCopilot.AI.Planner;

/// <summary>
/// Resolves the hadith book scope for a SearchHadith query. Shared by the estimate
/// (ResourceEstimator) and execute (Planner) phases so a query is always scoped to the
/// exact same book in both — otherwise the strategy can be picked under one book and the
/// results fetched under another. Resolution order: QUE book → alias → detected name.
/// </summary>
public static class BookScopeResolver
{
    public static async Task<string?> ResolveBookAsync(
        string? queBook,
        string originalQuery,
        IRetrievalService retrievalService,
        IRepository repository,
        AliasCache aliasCache,
        CancellationToken cancellationToken)
    {
        // Alias resolution may return null when the QUE already gave the canonical book
        // name — never drop a scope we already had. If we still have nothing, fall back to
        // deterministic book-name detection from the raw query so the scope works even when
        // the LLM understanding step misses the book slot.
        string? book = await ResolveAliasAsync(
            queBook, retrievalService, repository, aliasCache, cancellationToken);
        if (string.IsNullOrWhiteSpace(book))
            book = queBook;
        if (string.IsNullOrWhiteSpace(book))
            book = await repository.DetectBookNameAsync(originalQuery, cancellationToken);

        return book;
    }

    private static async Task<string?> ResolveAliasAsync(
        string? value,
        IRetrievalService retrievalService,
        IRepository repository,
        AliasCache aliasCache,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        // Check cache first
        if (aliasCache.TryGet(value, EmbeddingSourceType.HadithBook, out var cached))
            return cached;

        var id = await retrievalService
            .FindAliasesAsync(value, EmbeddingSourceType.HadithBook, cancellationToken)
            .ConfigureAwait(false);

        if (id is null)
        {
            aliasCache.Store(value, EmbeddingSourceType.HadithBook, null);
            return null;
        }

        var resolvedName = await repository
            .GetAliasesAsync(id.Value, EmbeddingSourceType.HadithBook, cancellationToken)
            .ConfigureAwait(false);

        aliasCache.Store(value, EmbeddingSourceType.HadithBook, resolvedName);
        return resolvedName;
    }
}
