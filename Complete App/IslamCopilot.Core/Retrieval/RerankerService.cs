using IslamCopilot.Core.Configuration;
using IslamCopilot.Core.Models.DTOs;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace IslamCopilot.Core.Retrieval
{
    public class RerankingService(AIConfig aIConfig)
    {
        private static readonly Uri RerankEndpoint =
        new("https://ai.api.nvidia.com/v1/retrieval/nvidia/reranking");
        private readonly HttpClient _http = new()
        {
            Timeout = TimeSpan.FromSeconds(300),
            DefaultRequestHeaders =
            {
                { "Authorization", $"Bearer {aIConfig.ApiKey}" },
                { "Accept", "application/json" }
            }
        };

        public async Task<List<EmbeddingRetrievalContent>> RerankAsync(
            string query,
            List<EmbeddingRetrievalContent> chunks,
            CancellationToken cancellationToken = default)
        {
            if (chunks.Count == 0)
                return [];

            var request = new RerankRequest
            {
                Model = aIConfig.RerankModel,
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

            Console.WriteLine($"Endpoint : {RerankEndpoint}");
            Console.WriteLine($"Model    : {aIConfig.RerankModel}");
            Console.WriteLine($"Query    : {query}");
            Console.WriteLine($"Passages : {chunks.Count}");

            var response = await _http.PostAsJsonAsync(
                RerankEndpoint,
                request,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);

                Console.WriteLine($"Status   : {(int)response.StatusCode} {response.StatusCode}");
                Console.WriteLine($"Response : {errorBody}");
            }

            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<RerankResponse>(cancellationToken);

            if (result?.Rankings is null || result.Rankings.Count == 0)
                return [];

            int keepCount = Math.Min(chunks.Count / 2, 25);

            return result.Rankings
                .OrderByDescending(r => r.LogitScore)
                .Take(keepCount)
                .Select(r => chunks[r.Index])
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

            [JsonPropertyName("logit")]
            public double LogitScore { get; init; }
        }
    }
}
