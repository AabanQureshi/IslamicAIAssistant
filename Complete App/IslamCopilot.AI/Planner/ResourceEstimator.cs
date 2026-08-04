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

    public ResourceEstimator(IRepository repository, IRetrievalService retrievalService)
    {
        _repository = repository;
        _retrievalService = retrievalService;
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
                EmbeddingSourceType.Ayah,
                ctx.CancellationToken),

            QueryOperation.SearchHadith => await EstimateSemanticAsync(
                ctx.Query.Retrieval.ElaboratedQuery,
                EmbeddingSourceType.Hadith,
                ctx.CancellationToken),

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

    private async Task<ResourceEstimate> EstimateSemanticAsync(
        string elaboratedQuery,
        EmbeddingSourceType sourceType,
        CancellationToken ct)
    {
        int count = await _retrievalService.CountWithinThresholdAsync(
            elaboratedQuery, sourceType, ct);

        return new ResourceEstimate
        {
            EstimatedCount = count,
            IsExact = true,
            Source = EstimateSource.VectorProbe,
            SourceLabel = sourceType == EmbeddingSourceType.Ayah ? "Quran verses" : "hadiths"
        };
    }
}
