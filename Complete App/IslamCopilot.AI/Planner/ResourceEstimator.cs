using IslamCopilot.AI.Models;
using IslamCopilot.AI.Models.Enums;
using IslamCopilot.AI.Retrieval;

namespace IslamCopilot.AI.Planner;

/// <summary>
/// Phase 1 of the pipeline: estimates how many results a query will produce
/// using lightweight COUNT queries or vector probes.
/// No full result materialization.
/// </summary>
public sealed class ResourceEstimator
{
    private readonly IRepository _repository;
    private readonly IRetrievalService _retrievalService;
    private readonly AliasCache _aliasCache;

    public ResourceEstimator(IRepository repository, IRetrievalService retrievalService, AliasCache aliasCache)
    {
        _repository = repository;
        _retrievalService = retrievalService;
        _aliasCache = aliasCache;
    }

    public async Task<ResourceEstimate> EstimateAsync(PipelineContext ctx)
    {
        var operation = ctx.Query.Operation;
        var entities = ctx.Query.Entities;

        return operation switch
        {
            QueryOperation.ExplainSurah or
            QueryOperation.ExplainAyah => await EstimateAyahReferenceAsync(entities, ctx.CancellationToken),

            QueryOperation.ExplainHadith => await EstimateHadithReferenceAsync(entities, ctx.CancellationToken),

            QueryOperation.SearchQuran => await EstimateSemanticAsync(
                ctx.Query.Retrieval.ElaboratedQuery,
                null,
                EmbeddingSourceType.Ayah,
                ctx.CancellationToken),

            QueryOperation.SearchHadith => await EstimateSemanticAsync(
                ctx.Query.Retrieval.ElaboratedQuery,
                await ResolveBookAsync(ctx, EmbeddingSourceType.Hadith, ctx.CancellationToken),
                EmbeddingSourceType.Hadith,
                ctx.CancellationToken),

            // Translation/Tafsir resolve a specific referenced ayah/surah — estimate against
            // that reference (a fixed int for one ayah) rather than the generic default.
            QueryOperation.TranslationLookup or
            QueryOperation.TafsirLookup => await EstimateAyahReferenceAsync(entities, ctx.CancellationToken),

            QueryOperation.MetadataLookup => new ResourceEstimate
            {
                EstimatedCount = 1,
                IsExact = true,
                Source = EstimateSource.Fixed,
                SourceLabel = "metadata"
            },

            QueryOperation.Greeting or
            QueryOperation.None => new ResourceEstimate
            {
                EstimatedCount = 0,
                IsExact = true,
                Source = EstimateSource.Fixed,
                SourceLabel = "query"
            },

            // Unhandled operations (TranslationLookup, TafsirLookup, Compare*) — assume small
            _ => new ResourceEstimate
            {
                EstimatedCount = 5,
                IsExact = false,
                Source = EstimateSource.Fixed,
                SourceLabel = "results"
            }
        };
    }

    private async Task<ResourceEstimate> EstimateAyahReferenceAsync(
        QueryEntities entities,
        CancellationToken ct)
    {
        int count = await _repository.CountAyahsAsync(entities, ct);
        return new ResourceEstimate
        {
            EstimatedCount = count,
            IsExact = true,
            Source = EstimateSource.DatabaseCount,
            SourceLabel = "Quran verses"
        };
    }

    private async Task<ResourceEstimate> EstimateHadithReferenceAsync(
        QueryEntities entities,
        CancellationToken ct)
    {
        int count = await _repository.CountHadithsAsync(entities, ct);
        return new ResourceEstimate
        {
            EstimatedCount = count,
            IsExact = true,
            Source = EstimateSource.DatabaseCount,
            SourceLabel = "hadiths"
        };
    }

    /// <summary>
    /// Resolves the book scope for a hadith search through the shared BookScopeResolver —
    /// the exact same resolution (QUE book → alias → detected name) that Planner.SearchHadith
    /// uses in the execute phase, so a query can never be estimated under one book and
    /// executed under another.
    /// </summary>
    private async Task<string?> ResolveBookAsync(PipelineContext ctx, EmbeddingSourceType sourceType, CancellationToken ct)
    {
        if (sourceType != EmbeddingSourceType.Hadith)
            return null;

        return await BookScopeResolver.ResolveBookAsync(
            ctx.Query.Entities.Book, ctx.Query.Retrieval.OriginalQuery,
            _retrievalService, _repository, _aliasCache, ct);
    }

    private async Task<ResourceEstimate> EstimateSemanticAsync(
        string elaboratedQuery,
        string? bookFilter,
        EmbeddingSourceType sourceType,
        CancellationToken ct)
    {
        int count = string.IsNullOrWhiteSpace(bookFilter)
            ? await _retrievalService.CountWithinThresholdAsync(elaboratedQuery, sourceType, ct)
            : await _retrievalService.CountWithinThresholdAsync(elaboratedQuery, bookFilter, sourceType, ct);

        return new ResourceEstimate
        {
            EstimatedCount = count,
            // A fuzzy vector probe (threshold-gated) is an approximation, not an exact
            // count — strategy selection must not treat it as precise.
            IsExact = false,
            Source = EstimateSource.VectorProbe,
            SourceLabel = sourceType == EmbeddingSourceType.Ayah ? "Quran verses" : "hadiths"
        };
    }
}
