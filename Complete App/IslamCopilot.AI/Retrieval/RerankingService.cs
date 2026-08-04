using IslamCopilot.AI.Configuration;
using IslamCopilot.AI.Models.DTOs;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace IslamCopilot.AI.Retrieval;

public class RerankingService : IRerankingService
{
    private static readonly Uri RerankEndpoint =
        new("https://ai.api.nvidia.com/v1/retrieval/nvidia/reranking");

    private readonly ILogger<RerankingService> _logger;
    private readonly HttpClient _http;
    private readonly string _model;

    public RerankingService(AIConfig aIConfig, ILogger<RerankingService> logger)
    {
        _logger = logger;
        _model = aIConfig.RerankModel;
        _http = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(300),
            DefaultRequestHeaders =
            {
                { "Authorization", $"Bearer {aIConfig.ApiKey}" },
                { "Accept", "application/json" }
            }
        };
    }

    public async Task<List<EmbeddingRetrievalContent>> RerankAsync(
        string query,
        List<EmbeddingRetrievalContent> chunks,
        CancellationToken cancellationToken = default)
    {
        if (chunks.Count == 0)
            return [];

        var request = new RerankRequest
        {
            Model = _model,
            Query = new QueryObject
            {
                Text = query
            },
            Passages = chunks
                .Select(c => new Passage
                {
                    Text = c.Content
                })
                .ToList()
        };

        _logger.LogInformation(
            "Reranking {Count} passages for query '{Query}' via {Endpoint}",
            chunks.Count, query, RerankEndpoint);

        var response = await _http.PostAsJsonAsync(
            RerankEndpoint,
            request,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError("Rerank failed: {(int)StatusCode} {StatusCode} — {Error}",
                (int)response.StatusCode, response.StatusCode, errorBody);
        }

        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<RerankResponse>(cancellationToken);

        if (result?.Rankings is null || result.Rankings.Count == 0)
            return [];

        // Keep the full candidate set — the strategy/MMR applies the final budget.
        // (The old min(count/2, 25) cap destroyed Categorized/Structured volume.)
        return result.Rankings
            .OrderByDescending(r => r.LogitScore)
            .Take(chunks.Count)
            .Select(r =>
            {
                var chunk = chunks[r.Index];
                chunk.Score = r.LogitScore;
                return chunk;
            })
            .ToList();
    }

    // ── Request models ────────────────────────────────────
    private class RerankRequest
    {
        [JsonPropertyName("model")]
        public string Model { get; init; } = string.Empty;

        [JsonPropertyName("query")]
        public QueryObject Query { get; init; } = new();

        [JsonPropertyName("passages")]
        public List<Passage> Passages { get; init; } = [];
    }

    private class QueryObject
    {
        [JsonPropertyName("text")]
        public string Text { get; init; } = string.Empty;
    }

    private class Passage
    {
        [JsonPropertyName("text")]
        public string Text { get; init; } = string.Empty;
    }

    // ── Response models ───────────────────────────────────
    private class RerankResponse
    {
        [JsonPropertyName("rankings")]
        public List<RerankResult> Rankings { get; init; } = [];
    }

    private class RerankResult
    {
        [JsonPropertyName("index")]
        public int Index { get; init; }

        [JsonPropertyName("logits")]
        public double LogitScore { get; init; }
    }
}
