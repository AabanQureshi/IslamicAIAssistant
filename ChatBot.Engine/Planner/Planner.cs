using ChatBot.Engine.Builder;
using ChatBot.Engine.Data;
using ChatBot.Engine.Extensions;
using ChatBot.Engine.Models;
using ChatBot.Engine.Models.DTOs;
using ChatBot.Engine.Models.Enums;
using ChatBot.Engine.Retrieval;

namespace ChatBot.Engine.Planner;

public sealed class Planner
{
    private readonly Repository _repository;
    private readonly ContextBuilder _contextBuilder;
    private readonly RetirevalService _retirevalService;
    private readonly RerankingService _rerankingService;

    public Planner(
        Repository repository,
        ContextBuilder contextBuilder,
        RetirevalService retirevalService,
        RerankingService rerankingService)
    {
        _repository = repository;
        _contextBuilder = contextBuilder;
        _retirevalService = retirevalService;
        _rerankingService = rerankingService;
    }

    public async Task<string> ExecutePlanAsync(
        QueryUnderstandingResult qr,
        CancellationToken cancellationToken)
    {
        var retrieval = await HandleOperation(
            qr.Operation,
            qr.Entities,
            qr.Language,
            qr.Retrieval,
            cancellationToken)
            .ConfigureAwait(false);

        return _contextBuilder.BuildContext(
            qr.Retrieval.OriginalQuery,
            qr.Retrieval.ElaboratedQuery,
            retrieval);
    }

    private async Task<RetrievalResult> HandleOperation(
        QueryOperation operation,
        QueryEntities entities,
        QueryLanguage language,
        RetrievalInfo retrieval,
        CancellationToken cancellationToken)
    {
        string languageCode = HelperMethods.LanguageToCode(language);

        switch (operation)
        {
            // -------------------------------------------------
            // Quran Reference
            // -------------------------------------------------

            case QueryOperation.ExplainSurah:
                {
                    var content = await _repository
                        .GetAyahAsync(
                            entities,
                            languageCode,
                            cancellationToken)
                        .ConfigureAwait(false);

                    return CreateResult(content);
                }

            case QueryOperation.ExplainAyah:
                {
                    var content = await _repository
                        .GetAyahAsync(
                            entities,
                            languageCode,
                            cancellationToken)
                        .ConfigureAwait(false);

                    var metadata = await _repository
                        .GetAyahMetadataAsync(
                            entities,
                            cancellationToken)
                        .ConfigureAwait(false);

                    return CreateResult(content, metadata);
                }

            // -------------------------------------------------
            // Hadith Reference
            // -------------------------------------------------

            case QueryOperation.ExplainHadith:
                {
                    await ResolveAliasesAsync(
                        entities,
                        cancellationToken)
                        .ConfigureAwait(false);

                    var content = await _repository
                        .GetHadithAsync(
                            entities,
                            languageCode,
                            cancellationToken)
                        .ConfigureAwait(false);

                    return CreateResult(content);
                }

            // -------------------------------------------------
            // Semantic Search
            // -------------------------------------------------

            case QueryOperation.SearchQuran:
                {
                    var content = await SemanticSearchAsync(
                        retrieval.ElaboratedQuery,
                        language,
                        EmbeddingSourceType.Ayah,
                        cancellationToken)
                        .ConfigureAwait(false);

                    return CreateResult(content);
                }

            case QueryOperation.SearchHadith:
                {
                    var content = await SemanticSearchAsync(
                        retrieval.ElaboratedQuery,
                        language,
                        EmbeddingSourceType.Hadith,
                        cancellationToken)
                        .ConfigureAwait(false);

                    return CreateResult(content);
                }

            // -------------------------------------------------
            // Not implemented yet
            // -------------------------------------------------

            case QueryOperation.MetadataLookup:
            case QueryOperation.Greeting:
            default:
                return new RetrievalResult();
        }
    }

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
            entities.Book,
            EmbeddingSourceType.HadithBook,
            cancellationToken);

        entities.Topic = await ResolveAliasAsync(
            entities.Topic,
            EmbeddingSourceType.HadithChapter,
            cancellationToken);

        entities.Scholar = await ResolveAliasAsync(
            entities.Scholar,
            EmbeddingSourceType.Scholar,
            cancellationToken);
    }

    private async Task<string?> ResolveAliasAsync(
        string? value,
        EmbeddingSourceType sourceType,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        var id = await _retirevalService
            .FindAliasesAsync(
                value,
                sourceType,
                cancellationToken)
            .ConfigureAwait(false);

        if (id is null)
            return null;

        return await _repository
            .GetAliasesAsync(
                id.Value,
                sourceType,
                cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<IEnumerable<EmbeddingRetrievalContent>> SemanticSearchAsync(
        string elaboratedQuery,
        QueryLanguage language,
        EmbeddingSourceType sourceType,
        CancellationToken cancellationToken)
    {
        var results = await _retirevalService
            .SemanticSearchAsync(
                elaboratedQuery,
                sourceType,
               cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        if (results.Count > 20)
        {
            results = await _rerankingService.RerankAsync(
                elaboratedQuery,
                results,
                cancellationToken);
        }
        if (language != QueryLanguage.English)
        {
            await _repository
                .ApplyTranslationAsync(
                    results,
                    HelperMethods.LanguageToCode(language),
                    sourceType,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        return results;
    }
}