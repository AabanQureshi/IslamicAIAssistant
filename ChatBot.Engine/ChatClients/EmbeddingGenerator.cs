using ChatBot.Engine.Configuration;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using System;
using System.ClientModel;
using System.Collections.Generic;
using System.Text;

namespace ChatBot.Engine.ChatClients
{
    public class EmbeddingGenerator : AIClient
    {
        public string? Model { get; }

        private readonly IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator;
        private readonly EmbeddingGenerationOptions _passageOptions = new()
        {
            AdditionalProperties = new()
            {
                ["input_type"] = "passage",
                ["truncate"] = "END"
            }
        };
        private readonly EmbeddingGenerationOptions _queryOptions = new()
        {
            AdditionalProperties = new()
            {
                ["input_type"] = "query",
                ["truncate"] = "END"
            }
        };
        public EmbeddingGenerator(AIConfig configuration) : base(configuration)
        {
            Model = configuration.EmbeddingModel;
            embeddingGenerator = openAIClient
                                .GetEmbeddingClient(Model)
                                .AsIEmbeddingGenerator();
        }

        public async Task<float[]> EmbedPassageAsync(string text, CancellationToken cancellationToken = default)
        {
            var embedding = await embeddingGenerator.GenerateAsync(text, _passageOptions, cancellationToken);
            return embedding.Vector.ToArray();
        }

        public async Task<IEnumerable<float[]>> EmbedPassageAsync(List<string> texts, CancellationToken cancellationToken = default)
        {
            var result = await embeddingGenerator.GenerateAsync(texts, _passageOptions, cancellationToken);
            return result.Select(e => e.Vector.ToArray());
        }

        public async Task<float[]> EmbedQueryAsync(string text, CancellationToken cancellationToken = default)
        {
            var embedding = await embeddingGenerator.GenerateAsync(text, _queryOptions, cancellationToken);
            return embedding.Vector.ToArray();
        }

        public async Task<IEnumerable<float[]>> EmbedQueryAsync(List<string> texts, CancellationToken cancellationToken = default)
        {
            var result = await embeddingGenerator.GenerateAsync(texts, _queryOptions, cancellationToken);
            return result.Select(e => e.Vector.ToArray());
        }
    }
}
