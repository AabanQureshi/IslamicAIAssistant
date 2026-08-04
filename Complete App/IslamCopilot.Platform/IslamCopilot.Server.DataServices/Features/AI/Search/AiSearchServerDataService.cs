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

        foreach (var sourceType in sources)
        {
            var matches = await _retrieval.SemanticSearchAsync(
                elaborated, sourceType, request.MaxResults, cancellationToken);

            results.AddRange(await HydrateAsync(matches, sourceType, langCode, cancellationToken));
        }

        return new AiSearchResponse
        {
            ElaboratedQuery = elaborated,
            Strategy = understanding.Retrieval.Strategy.ToString(),
            Results = results.OrderByDescending(r => r.Score).Take(request.MaxResults).ToList()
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

        if (sourceType == EmbeddingSourceType.Ayah)
        {
            var hydrated = await _repository.HydrateAyahsAsync(ids, langCode, ct);
            return hydrated.Values.Select(a => new AiSearchResult
            {
                Type = "Quran",
                Reference = $"Surah {a.SurahName} {a.SurahNumber}:{a.AyahNumber}",
                Arabic = a.Arabic,
                Translation = a.Translation,
                Score = 0.5 // placeholder; score requires vector distance plumbing
            }).ToList();
        }
        else
        {
            var hydrated = await _repository.HydrateHadithsAsync(ids, langCode, ct);
            return hydrated.Values.Select(h => new AiSearchResult
            {
                Type = "Hadith",
                Reference = $"{h.Book} · {h.HadithNumber}",
                Arabic = h.Arabic,
                Translation = h.Translation,
                Grade = h.Grade,
                Score = 0.5
            }).ToList();
        }
    }
}
