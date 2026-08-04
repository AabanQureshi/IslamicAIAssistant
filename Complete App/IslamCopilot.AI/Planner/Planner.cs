using IslamCopilot.AI.Builder;
using IslamCopilot.AI.Extensions;
using IslamCopilot.AI.Models;
using IslamCopilot.AI.Models.DTOs;
using IslamCopilot.AI.Models.Enums;
using IslamCopilot.AI.Planner.Strategies;
using IslamCopilot.AI.Retrieval;
using Microsoft.Extensions.Logging;

namespace IslamCopilot.AI.Planner;

public sealed class Planner : IPlanner
{
    private readonly IRepository _repository;
    private readonly IContextBuilder _contextBuilder;
    private readonly IRetrievalService _retrievalService;
    private readonly IRerankingService _rerankingService;
    private readonly ResourceEstimator _estimator;
    private readonly StrategySelector _strategySelector;
    private readonly IReadOnlyDictionary<ProcessingStrategy, IProcessingStrategy> _strategies;
    private readonly AliasCache _aliasCache;
    private readonly ILogger<Planner> _logger;

    public Planner(
        IRepository repository,
        IContextBuilder contextBuilder,
        IRetrievalService retrievalService,
        IRerankingService rerankingService,
        ResourceEstimator estimator,
        StrategySelector strategySelector,
        IReadOnlyDictionary<ProcessingStrategy, IProcessingStrategy> strategies,
        AliasCache aliasCache,
        ILogger<Planner> logger)
    {
        _repository = repository;
        _contextBuilder = contextBuilder;
        _retrievalService = retrievalService;
        _rerankingService = rerankingService;
        _estimator = estimator;
        _strategySelector = strategySelector;
        _strategies = strategies;
        _aliasCache = aliasCache;
        _logger = logger;
    }

    /// <summary>
    /// Execute the 4-phase pipeline: Estimate → Select Strategy → Execute → Assemble.
    /// </summary>
    public async Task<PlanExecutionResult> ExecutePlanAsync(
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

        _logger.LogInformation("Pipeline complete: {Snapshot}", snapshot);

        return new PlanExecutionResult(ctx.FinalContext, snapshot, ctx.StatusMessage, ctx.RawRetrieval!);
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

    /// <summary>
    /// Per-strategy retrieval budget for reference lookups. Categorized/Structured need the
    /// full surah (max 286 ayahs) so answers are not silently truncated at a fixed cap.
    /// </summary>
    private static int ReferenceBudget(ProcessingStrategy strategy) => strategy switch
    {
        ProcessingStrategy.Direct => 30,
        ProcessingStrategy.Ranked => 100,
        _ => 300
    };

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
                        .GetAyahAsync(entities, languageCode, ct, ReferenceBudget(ctx.SelectedStrategy))
                        .ConfigureAwait(false);
                    return CreateResult(content);
                }

            case QueryOperation.ExplainAyah:
                {
                    var content = await _repository
                        .GetAyahAsync(entities, languageCode, ct, ReferenceBudget(ctx.SelectedStrategy))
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
                        .GetHadithAsync(entities, languageCode, ct, ReferenceBudget(ctx.SelectedStrategy))
                        .ConfigureAwait(false);
                    return CreateResult(content);
                }

            // ── Semantic Search ──
            case QueryOperation.SearchQuran:
                {
                    var content = await SemanticSearchAsync(
                            retrieval.ElaboratedQuery, null, language,
                            EmbeddingSourceType.Ayah, ct)
                        .ConfigureAwait(false);
                    return CreateResult(content);
                }

            case QueryOperation.SearchHadith:
                {
                    // A query naming a book (e.g. "Roza ke bare mein hadith, sahih muslim sa")
                    // must be scoped to that book — otherwise the book name becomes vector noise
                    // and the whole corpus matches, forcing the aggregate-only Structured strategy.
                    string? originalBook = entities.Book;
                    await ResolveAliasesAsync(entities, ct).ConfigureAwait(false);

                    // Alias resolution may return null when the QUE already gave the canonical
                    // book name — never drop a scope we already had. If we still have nothing,
                    // fall back to deterministic book-name detection from the raw query so the
                    // scope works even when the LLM understanding step misses the book slot.
                    string? book = entities.Book;
                    if (string.IsNullOrWhiteSpace(book))
                        book = originalBook;
                    if (string.IsNullOrWhiteSpace(book))
                        book = await _repository.DetectBookNameAsync(retrieval.OriginalQuery, ct).ConfigureAwait(false);

                    var content = await SemanticSearchAsync(
                            retrieval.ElaboratedQuery, book, language,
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

            // ── Translation / Tafsir Lookup ──
            case QueryOperation.TranslationLookup:
                {
                    var content = await _repository
                        .GetAyahAsync(entities, languageCode, ct, ReferenceBudget(ctx.SelectedStrategy))
                        .ConfigureAwait(false);
                    return CreateResult(content);
                }

            case QueryOperation.TafsirLookup:
                {
                    var content = await _repository
                        .GetAyahAsync(entities, languageCode, ct, ReferenceBudget(ctx.SelectedStrategy))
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

        var id = await _retrievalService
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

    // Minimum top rerank logit for a result set to be considered confident. Below this the
    // retrieval is too weak to answer from — the no-match guard refuses instead of letting
    // the model guess on irrelevant context.
    private const double MinConfidenceScore = 0.0;

    private async Task<IEnumerable<IKnowledgeContent>> SemanticSearchAsync(
        string elaboratedQuery,
        string? bookFilter,
        QueryLanguage language,
        EmbeddingSourceType sourceType,
        CancellationToken cancellationToken)
    {
        var results = string.IsNullOrWhiteSpace(bookFilter)
            ? await _retrievalService
                .SemanticSearchAsync(elaboratedQuery, sourceType,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false)
            : await _retrievalService
                .SemanticSearchAsync(elaboratedQuery, bookFilter, sourceType,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

        // No candidates at all — return nothing immediately so the no-match guard refuses
        // rather than assembling an empty context and letting the AI guess. (Previously an
        // empty result slipped past the confidence gate below, which short-circuited on
        // results.Count == 0 and fell through to hydrate nothing.)
        if (results.Count == 0)
            return [];

        // Always rerank (2+ candidates) — precision comes from the reranker, not cosine.
        if (results.Count > 1)
        {
            results = await _rerankingService.RerankAsync(
                elaboratedQuery, results, cancellationToken);
        }

        // Confidence gate: if the top rerank logit is below the floor, the retrieval is too
        // weak to answer from — return nothing so the no-match guard refuses.
        if (results.Count > 0 && results[0].Score < MinConfidenceScore)
            return [];

        // Hydrate top results: replace raw embedding chunks with actual structured data
        var hydrated = await HydrateTopResults(
            results, language, sourceType, cancellationToken)
            .ConfigureAwait(false);

        // MMR diversity pass over the HYDRATED DTOs — never raw embedding chunks.
        // Fixed ordering: rerank → hydrate → MMR, so the diversity filter sees real
        // content and the reranker's ordering is preserved for the top of the list.
        if (hydrated.Count > 25)
        {
            hydrated = MmrFilter.Apply(hydrated, 25);
        }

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
