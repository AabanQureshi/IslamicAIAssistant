using IslamCopilot.Core.Builder;
using IslamCopilot.Core.Data;
using IslamCopilot.Core.Extensions;
using IslamCopilot.Core.Models;
using IslamCopilot.Core.Models.DTOs;
using IslamCopilot.Core.Models.Enums;
using IslamCopilot.Core.Planner.Strategies;
using IslamCopilot.Core.Retrieval;

namespace IslamCopilot.Core.Planner;

public sealed class Planner
{
    private readonly Repository _repository;
    private readonly ContextBuilder _contextBuilder;
    private readonly RetirevalService _retirevalService;
    private readonly RerankingService _rerankingService;
    private readonly ResourceEstimator _estimator;
    private readonly StrategySelector _strategySelector;
    private readonly IReadOnlyDictionary<ProcessingStrategy, IProcessingStrategy> _strategies;
    private readonly AliasCache _aliasCache;

    public Planner(
        Repository repository,
        ContextBuilder contextBuilder,
        RetirevalService retirevalService,
        RerankingService rerankingService,
        ResourceEstimator estimator,
        StrategySelector strategySelector,
        IReadOnlyDictionary<ProcessingStrategy, IProcessingStrategy> strategies,
        AliasCache aliasCache)
    {
        _repository = repository;
        _contextBuilder = contextBuilder;
        _retirevalService = retirevalService;
        _rerankingService = rerankingService;
        _estimator = estimator;
        _strategySelector = strategySelector;
        _strategies = strategies;
        _aliasCache = aliasCache;
    }

    /// <summary>
    /// Execute the 4-phase pipeline: Estimate → Select Strategy → Execute → Assemble.
    /// </summary>
    /// <returns>(assembled context string, pipeline telemetry, optional status preamble).</returns>
    public async Task<(string Context, PipelineSnapshot Telemetry, string? StatusMessage)> ExecutePlanAsync(
        QueryUnderstandingResult qr,
        CancellationToken cancellationToken)
    {
        var ctx = new PipelineContext
        {
            Query = qr,
            CancellationToken = cancellationToken
        };

        ctx.Telemetry.TotalTimer.Start();

        // ── Phase 1: Estimate ──
        ctx.Telemetry.EstimateTimer.Start();
        ctx.Estimate = await _estimator.EstimateAsync(ctx);
        ctx.Telemetry.EstimateTimer.Stop();

        // Build the status preamble immediately after estimate
        ctx.StatusMessage = BuildStatusMessage(ctx);

        // ── Phase 2: Select Strategy ──
        ctx.Telemetry.StrategyTimer.Start();
        ctx.SelectedStrategy = _strategySelector.Select(ctx.Estimate);
        ctx.Telemetry.StrategyTimer.Stop();

        // ── Phase 3: Execute (fetch data) ──
        ctx.Telemetry.ExecuteTimer.Start();
        ctx.RawRetrieval = await ExecuteOperationAsync(ctx);
        ctx.Telemetry.ExecuteTimer.Stop();

        // ── Phase 4: Assemble (strategy-specific context building) ──
        ctx.Telemetry.AssembleTimer.Start();
        var strategy = _strategies[ctx.SelectedStrategy];
        ctx.FinalContext = strategy.AssembleContext(
            ctx.Query.Retrieval.OriginalQuery,
            ctx.Query.Retrieval.ElaboratedQuery,
            ctx.RawRetrieval);
        ctx.Telemetry.AssembleTimer.Stop();

        ctx.Telemetry.TotalTimer.Stop();

        var snapshot = ctx.Telemetry.Snapshot();
        snapshot.StrategyName = ctx.SelectedStrategy.ToString();

        return (ctx.FinalContext, snapshot, ctx.StatusMessage);
    }

    // ── Status message ─────────────────────────────────────────

    private static string? BuildStatusMessage(PipelineContext ctx)
    {
        var estimate = ctx.Estimate;
        if (estimate is null || estimate.EstimatedCount == 0)
            return null;

        var operation = ctx.Query.Operation;
        var entities = ctx.Query.Entities;

        string detail = operation switch
        {
            QueryOperation.ExplainSurah when entities.Surah.HasValue
                => $"Looking up Surah {entities.Surah}…",

            QueryOperation.ExplainAyah when entities.Surah.HasValue && entities.Ayah.HasValue
                => $"Looking up Ayah {entities.Ayah} of Surah {entities.Surah}…",

            QueryOperation.ExplainHadith when !string.IsNullOrWhiteSpace(entities.HadithNumber)
                => $"Looking up Hadith {entities.HadithNumber}…",

            QueryOperation.ExplainHadith when !string.IsNullOrWhiteSpace(entities.Book)
                => $"Searching hadiths from {entities.Book}…",

            QueryOperation.SearchQuran or QueryOperation.SearchHadith
                when estimate.EstimatedCount > 1000
                => $"{estimate.EstimatedCount:N0} matching {estimate.SourceLabel} found — generating a structured summary…",

            QueryOperation.SearchQuran or QueryOperation.SearchHadith
                => $"Searching {estimate.EstimatedCount} {estimate.SourceLabel}…",

            QueryOperation.MetadataLookup => "Looking up metadata…",

            _ => null
        };

        return detail;
    }

    // ── Phase 3: Data execution ─────────────────────────────────

    private async Task<RetrievalResult> ExecuteOperationAsync(PipelineContext ctx)
    {
        var operation = ctx.Query.Operation;
        var entities = ctx.Query.Entities;
        var language = ctx.Query.Language;
        var retrieval = ctx.Query.Retrieval;
        var ct = ctx.CancellationToken;

        string languageCode = HelperMethods.LanguageToCode(language);

        switch (operation)
        {
            // ── Quran Reference ──
            case QueryOperation.ExplainSurah:
                {
                    var content = await _repository
                        .GetAyahAsync(entities, languageCode, ct)
                        .ConfigureAwait(false);
                    return CreateResult(content);
                }

            case QueryOperation.ExplainAyah:
                {
                    var content = await _repository
                        .GetAyahAsync(entities, languageCode, ct)
                        .ConfigureAwait(false);
                    var metadata = await _repository
                        .GetAyahMetadataAsync(entities, ct)
                        .ConfigureAwait(false);
                    return CreateResult(content, metadata);
                }

            // ── Hadith Reference ──
            case QueryOperation.ExplainHadith:
                {
                    await ResolveAliasesAsync(entities, ct).ConfigureAwait(false);
                    var content = await _repository
                        .GetHadithAsync(entities, languageCode, ct)
                        .ConfigureAwait(false);
                    return CreateResult(content);
                }

            // ── Semantic Search ──
            case QueryOperation.SearchQuran:
                {
                    var content = await SemanticSearchAsync(
                        retrieval.ElaboratedQuery, language,
                        EmbeddingSourceType.Ayah, ct)
                        .ConfigureAwait(false);
                    return CreateResult(content);
                }

            case QueryOperation.SearchHadith:
                {
                    var content = await SemanticSearchAsync(
                        retrieval.ElaboratedQuery, language,
                        EmbeddingSourceType.Hadith, ct)
                        .ConfigureAwait(false);
                    return CreateResult(content);
                }

            // ── Metadata Lookup (now wired) ──
            case QueryOperation.MetadataLookup:
                {
                    var metadata = await _repository
                        .GetBoundaryMetadataAsync(entities, ct)
                        .ConfigureAwait(false);

                    // Also fetch ayah-level metadata if surah+ayah specified
                    if (entities.Surah.HasValue && entities.Ayah.HasValue)
                    {
                        var ayahMeta = await _repository
                            .GetAyahMetadataAsync(entities, ct)
                            .ConfigureAwait(false);
                        foreach (var kvp in ayahMeta)
                            metadata[kvp.Key] = kvp.Value;
                    }

                    return new RetrievalResult
                    {
                        Contents = [],
                        Metadata = metadata
                    };
                }

            // ── Translation / Tafsir Lookup (stubs — hook up when data is available) ──
            case QueryOperation.TranslationLookup:
                {
                    // For now, fall through to Ayah lookup with translation
                    var content = await _repository
                        .GetAyahAsync(entities, languageCode, ct)
                        .ConfigureAwait(false);
                    return CreateResult(content);
                }

            case QueryOperation.TafsirLookup:
                {
                    // For now, fall through to Ayah lookup (which includes tafsir)
                    var content = await _repository
                        .GetAyahAsync(entities, languageCode, ct)
                        .ConfigureAwait(false);
                    return CreateResult(content);
                }

            case QueryOperation.Greeting:
            case QueryOperation.None:
            default:
                return new RetrievalResult();
        }
    }

    // ── Helpers ─────────────────────────────────────────────────

    private static RetrievalResult CreateResult(
        IEnumerable<IKnowledgeContent> contents,
        Dictionary<string, object>? metadata = null)
    {
        return new RetrievalResult
        {
            Contents = contents,
            Metadata = metadata ?? []
        };
    }

    private async Task ResolveAliasesAsync(
        QueryEntities entities,
        CancellationToken cancellationToken)
    {
        entities.Book = await ResolveAliasAsync(
            entities.Book, EmbeddingSourceType.HadithBook, cancellationToken);

        entities.Topic = await ResolveAliasAsync(
            entities.Topic, EmbeddingSourceType.HadithChapter, cancellationToken);

        entities.Scholar = await ResolveAliasAsync(
            entities.Scholar, EmbeddingSourceType.Scholar, cancellationToken);
    }

    private async Task<string?> ResolveAliasAsync(
        string? value,
        EmbeddingSourceType sourceType,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        // Check cache first
        if (_aliasCache.TryGet(value, sourceType, out var cached))
            return cached;

        var id = await _retirevalService
            .FindAliasesAsync(value, sourceType, cancellationToken)
            .ConfigureAwait(false);

        if (id is null)
        {
            _aliasCache.Store(value, sourceType, null);
            return null;
        }

        var resolvedName = await _repository
            .GetAliasesAsync(id.Value, sourceType, cancellationToken)
            .ConfigureAwait(false);

        _aliasCache.Store(value, sourceType, resolvedName);
        return resolvedName;
    }

    private async Task<IEnumerable<IKnowledgeContent>> SemanticSearchAsync(
        string elaboratedQuery,
        QueryLanguage language,
        EmbeddingSourceType sourceType,
        CancellationToken cancellationToken)
    {
        var results = await _retirevalService
            .SemanticSearchAsync(elaboratedQuery, sourceType,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        if (results.Count > 20)
        {
            results = await _rerankingService.RerankAsync(
                elaboratedQuery, results, cancellationToken);
        }

        // Hydrate top results: replace raw embedding chunks with actual structured data
        var hydrated = await HydrateTopResults(
            results, language, sourceType, cancellationToken)
            .ConfigureAwait(false);

        return hydrated;
    }

    /// <summary>
    /// Replace the raw EmbeddingRetrievalContent chunks (which may be cross-reference
    /// text like "A similar hadith has been narrated by…") with actual structured data
    /// from the Repository. One batch DB query replaces N individual queries.
    /// </summary>
    private async Task<List<IKnowledgeContent>> HydrateTopResults(
        List<EmbeddingRetrievalContent> results,
        QueryLanguage language,
        EmbeddingSourceType sourceType,
        CancellationToken cancellationToken)
    {
        string langCode = HelperMethods.LanguageToCode(language);
        var ids = results.Select(r => r.SourceId).ToList();

        Dictionary<long, IKnowledgeContent> hydrated = sourceType switch
        {
            EmbeddingSourceType.Ayah =>
                (await _repository.HydrateAyahsAsync(ids, langCode, cancellationToken)
                    .ConfigureAwait(false))
                    .ToDictionary(kvp => kvp.Key, kvp => (IKnowledgeContent)kvp.Value),

            EmbeddingSourceType.Hadith =>
                (await _repository.HydrateHadithsAsync(ids, langCode, cancellationToken)
                    .ConfigureAwait(false))
                    .ToDictionary(kvp => kvp.Key, kvp => (IKnowledgeContent)kvp.Value),

            _ => new Dictionary<long, IKnowledgeContent>()
        };

        return results
            .Select(r => hydrated.TryGetValue(r.SourceId, out var h) ? h : (IKnowledgeContent)r)
            .Where(item => !IsChainReferenceOnly(item))
            .ToList();
    }

    /// <summary>
    /// Detect hadiths whose English text is just a chain-reference
    /// ("A similar hadith has been narrated by…") rather than actual hadith content.
    /// These are cross-references within Sahih Muslim and contain no real content.
    /// </summary>
    private static bool IsChainReferenceOnly(IKnowledgeContent content)
    {
        if (content is not HadithContent hadith)
            return false;

        string translation = hadith.Translation?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(translation))
            return true; // no content at all

        // If the translation is long enough (> 120 chars), it likely has real content
        // even if it contains some chain-reference words. Don't filter these.
        if (translation.Length > 120)
            return false;

        string lower = translation.ToLowerInvariant();

        // ── Direct chain-reference patterns ──
        return lower.Contains("similar hadith")
            || lower.Contains("another hadith")
            || lower.Contains("same chain of transmitters")
            || lower.Contains("similar chain of transmitters")
            || lower.Contains("another chain of transmitters")
            || lower.Contains("with this chain")
            || lower.Contains("with the same chain")
            || lower.Contains("with a similar chain")
            || lower.Contains("through another chain")
            || lower.Contains("through the same chain")
            || lower.Contains("in this isnad")
            || lower.Contains("in the meaning of")
            || lower.Contains("mursal report")
            || lower.Contains("mursal, report")
            || lower.Contains("quoted the same")
            || lower.Contains("in connection with")
            || lower.Contains("report was narrated")
            || lower.Contains("was narrated from")
            || lower.Contains("has been narrated from")
            || lower.Contains("similar to no");
    }
}
