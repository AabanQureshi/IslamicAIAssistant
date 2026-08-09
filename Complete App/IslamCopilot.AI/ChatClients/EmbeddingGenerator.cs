using IslamCopilot.AI.Configuration;
using Microsoft.Extensions.AI;

namespace IslamCopilot.AI.ChatClients;

public class EmbeddingGenerator : AIClient, IEmbeddingGenerator
{
    public string? Model { get; }

    private readonly IEmbeddingGenerator<string, Embedding<float>>? embeddingGenerator;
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
        embeddingGenerator = IsConfigured
            ? openAIClient!.GetEmbeddingClient(Model).AsIEmbeddingGenerator()
            : null;
    }

    // Reached when the AI provider is unconfigured but an embedding is still requested.
    // The chat pipeline short-circuits on IsConfigured before reaching here; this is a
    // defensive error for any independent retrieval/ad-hoc call that skips that guard.
    private static InvalidOperationException NotConfigured() =>
        new("AI embedding is not configured (missing API key/base URL) — enable NvidiaAI or LocalAI in appsettings to use semantic retrieval.");

    // nemotron-3-embed-1b outputs 2048 dims — over the HNSW cap (2000) on pgvector < 0.7.
    // The model explicitly supports retaining the first 1024 dims (sliced vectors must be
    // L2-normalized again before similarity scoring). 1024 fits HNSW on any pgvector.
    private const int EmbeddingDim = 1024;

    private static float[] TruncateAndNormalize(float[] vector)
    {
        var sliced = new float[EmbeddingDim];
        Array.Copy(vector, sliced, Math.Min(EmbeddingDim, vector.Length));

        double norm = 0;
        foreach (var v in sliced) norm += v * v;
        norm = Math.Sqrt(norm);
        if (norm > 0)
            for (int i = 0; i < sliced.Length; i++) sliced[i] = (float)(sliced[i] / norm);

        return sliced;
    }

    public async Task<float[]> EmbedPassageAsync(string text, CancellationToken cancellationToken = default)
    {
        if (embeddingGenerator is null) throw NotConfigured();
        var embedding = await embeddingGenerator.GenerateAsync(text, _passageOptions, cancellationToken);
        return TruncateAndNormalize(embedding.Vector.ToArray());
    }

    public async Task<IEnumerable<float[]>> EmbedPassageAsync(List<string> texts, CancellationToken cancellationToken = default)
    {
        if (embeddingGenerator is null) throw NotConfigured();
        var result = await embeddingGenerator.GenerateAsync(texts, _passageOptions, cancellationToken);
        return result.Select(e => TruncateAndNormalize(e.Vector.ToArray()));
    }

    public async Task<float[]> EmbedQueryAsync(string text, CancellationToken cancellationToken = default)
    {
        if (embeddingGenerator is null) throw NotConfigured();
        var embedding = await embeddingGenerator.GenerateAsync(text, _queryOptions, cancellationToken);
        return TruncateAndNormalize(embedding.Vector.ToArray());
    }

    public async Task<IEnumerable<float[]>> EmbedQueryAsync(List<string> texts, CancellationToken cancellationToken = default)
    {
        if (embeddingGenerator is null) throw NotConfigured();
        var result = await embeddingGenerator.GenerateAsync(texts, _queryOptions, cancellationToken);
        return result.Select(e => TruncateAndNormalize(e.Vector.ToArray()));
    }
}
