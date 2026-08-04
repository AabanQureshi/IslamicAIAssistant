using IslamCopilot.AI.ChatClients;
using IslamCopilot.AI.Configuration;
using IslamCopilot.Server.Data.EF;
using IslamCopilot.AI.Models.Enums;
using IslamCopilot.AI.Retrieval;
using Pgvector;
using Microsoft.EntityFrameworkCore;

namespace IslamCopilot.AI.Tests.Integration;

/// <summary>
/// The semantic-search threshold is a private const (0.5) applied as
/// <c>CosineDistance &lt;= threshold</c> inside the SQL predicate, so it can only be
/// exercised against a real pgvector database. Seeds three embeddings whose cosine
/// distance to the query vector is ~0.49, ~0.50 and ~0.51 and asserts the two
/// within the boundary are returned and the one outside is not.
/// </summary>
public class RetrievalThresholdTests
{
    [Fact]
    [Trait("Category", "Integration")]
    public async Task SemanticSearch_IncludesDistanceAt49And50_Excludes51()
    {
        await using var db = await IntegrationTestDatabase.CreateAsync();
        if (db is null) return; // DB unreachable -> skip

        await SeedThresholdEmbeddingsAsync(db);

        // The queryVector overloads never touch the embedding generator, so a dummy
        // config is enough.
        var service = new RetrievalService(
            db.CreateFactory(),
            new EmbeddingGenerator(new AIConfig
            {
                ApiKey = "unused",
                BaseUrl = "http://localhost",
                EmbeddingModel = "unused"
            }));

        var queryVector = new float[4096];
        queryVector[0] = 1f; // unit vector along dimension 0

        int count = await service.CountWithinThresholdAsync(
            "threshold probe", EmbeddingSourceType.Ayah, queryVector);

        Assert.Equal(2, count); // 0.49 and 0.50 in; 0.51 out

        var results = await service.SemanticSearchAsync(
            "threshold probe", EmbeddingSourceType.Ayah, queryVector);

        Assert.Equal(2, results.Count);
        Assert.Equal(1L, results[0].SourceId); // distance ~0.49, nearest first
        Assert.Equal(2L, results[1].SourceId); // distance ~0.50
    }

    // ── Helpers ────────────────────────────────────────────────

    /// <summary>
    /// Query is [1, 0, 0, ...]. A vector [x, 1, 0, ...] has cosine distance
    /// 1 - x / sqrt(x^2 + 1). Picks x so the distances straddle 0.5 robustly
    /// (with a small FP-safe margin away from the exact boundary).
    /// </summary>
    private static async Task SeedThresholdEmbeddingsAsync(IntegrationTestDatabase db)
    {
        await using var ctx = db.CreateFactory().CreateDbContext();

        // dist ~0.49 (cos 0.51)
        ctx.Embeddings.Add(Embedding(1, XFor(0.51)));
        // dist ~0.50 boundary, kept inside by using x slightly above sqrt(1/3)
        ctx.Embeddings.Add(Embedding(2, XFor(0.50) + 0.00002));
        // dist ~0.51 (cos 0.49)
        ctx.Embeddings.Add(Embedding(3, XFor(0.49)));

        await ctx.SaveChangesAsync();
    }

    private static double XFor(double cos) => cos / Math.Sqrt(1.0 - cos * cos);

    private static Embedding Embedding(long id, double x)
    {
        var v = new float[4096];
        v[0] = (float)x;
        v[1] = 1f;
        return new Embedding
        {
            Id = id,
            Sourcetype = EmbeddingSourceType.Ayah.ToString(),
            Sourceid = id,
            Model = "test",
            Content = $"threshold probe {id}",
            Vector = new Vector(v),
            Createdat = DateTime.UtcNow
        };
    }
}
