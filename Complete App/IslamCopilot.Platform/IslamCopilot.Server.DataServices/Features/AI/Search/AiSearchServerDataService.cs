using IslamCopilot.AI.ChatClients;
using IslamCopilot.AI.Models.DTOs;
using IslamCopilot.AI.Models.Enums;
using IslamCopilot.AI.Retrieval;
using IslamCopilot.ServiceContracts.Features.AI.Search;

namespace IslamCopilot.Server.DataServices.Features.AI.Search;

/// <summary>
/// Structured search: runs semantic retrieval through the ported engine and hydrates
/// results into typed DTOs with citations. No LLM answer generation.
/// </summary>
public class AiSearchServerDataService : IAiSearchDataService
{
    private readonly IQueryUnderstandingEngine _que;
    private readonly IRetrievalService _retrieval;
    private readonly IRepository _repository;

    public AiSearchServerDataService(
        IQueryUnderstandingEngine que,
        IRetrievalService retrieval,
        IRepository repository)
    {
        _que = que;
        _retrieval = retrieval;
        _repository = repository;
    }

    public async Task<AiSearchResponse> SearchAsync(AiSearchRequest request, CancellationToken cancellationToken)
    {
        var language = request.Language == "ur" ? QueryLanguage.Urdu
                     : request.Language == "ar" ? QueryLanguage.Arabic
                     : QueryLanguage.English;
        var langCode = language == QueryLanguage.Urdu ? "ur" : language == QueryLanguage.Arabic ? "ar" : "en";

        // Use QUE to build the elaborated query for better vector matching.
        var understanding = await _que.UnderstandQueryAsync(request.Query, cancellationToken);
        var elaborated = understanding.Retrieval.ElaboratedQuery;

        var results = new List<AiSearchResult>();
        var sources = request.Source switch
        {
            "quran" => new[] { EmbeddingSourceType.Ayah },
            "hadith" => new[] { EmbeddingSourceType.Hadith },
            _ => new[] { EmbeddingSourceType.Ayah, EmbeddingSourceType.Hadith }
        };

        // Guard the count requested: 0/negative MaxResults would make Take drop everything
        // (and a huge value would weigh down the response). Clamp to a sane [1, 50] window.
        var maxResults = Math.Clamp(request.MaxResults, 1, 50);

        foreach (var sourceType in sources)
        {
            var matches = await _retrieval.SemanticSearchAsync(
                elaborated, sourceType, maxResults, cancellationToken);

            results.AddRange(await HydrateAsync(matches, sourceType, langCode, cancellationToken));
        }

        return new AiSearchResponse
        {
            ElaboratedQuery = elaborated,
            Strategy = understanding.Retrieval.Strategy.ToString(),
            Results = results.OrderByDescending(r => r.Score).Take(maxResults).ToList()
        };
    }

    private async Task<IReadOnlyList<AiSearchResult>> HydrateAsync(
        List<EmbeddingRetrievalContent> matches,
        EmbeddingSourceType sourceType,
        string langCode,
        CancellationToken ct)
    {
        var ids = matches.Select(m => m.SourceId).ToList();
        if (ids.Count == 0) return [];

        // Real relevance score from retrieval (1 - cosine distance); matches are
        // unique by SourceId (RetrievalService dedups), so a straight lookup is safe.
        var scoreBySourceId = matches.ToDictionary(m => m.SourceId, m => m.Score);

        if (sourceType == EmbeddingSourceType.Ayah)
        {
            var hydrated = await _repository.HydrateAyahsAsync(ids, langCode, ct);
            return hydrated.Select(kvp => new AiSearchResult
            {
                Type = "Quran",
                Reference = $"Surah {kvp.Value.SurahName} {kvp.Value.SurahNumber}:{kvp.Value.AyahNumber}",
                Arabic = kvp.Value.Arabic,
                Translation = kvp.Value.Translation,
                Score = scoreBySourceId.TryGetValue(kvp.Key, out var score) ? score : 0.0
            }).ToList();
        }
        else
        {
            var hydrated = await _repository.HydrateHadithsAsync(ids, langCode, ct);
            return hydrated.Select(kvp => new AiSearchResult
            {
                Type = "Hadith",
                Reference = $"{kvp.Value.Book} · {kvp.Value.HadithNumber}",
                Arabic = kvp.Value.Arabic,
                Translation = kvp.Value.Translation,
                Grade = kvp.Value.Grade,
                Score = scoreBySourceId.TryGetValue(kvp.Key, out var score) ? score : 0.0
            }).ToList();
        }
    }
}
