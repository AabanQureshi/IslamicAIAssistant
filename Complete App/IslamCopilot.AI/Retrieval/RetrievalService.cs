using IslamCopilot.AI.ChatClients;
using IslamCopilot.AI.Models.DTOs;
using IslamCopilot.AI.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Pgvector;
using Pgvector.EntityFrameworkCore;

namespace IslamCopilot.AI.Retrieval;

public class RetrievalService : IRetrievalService
{
    private readonly IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> _factory;
    private readonly IEmbeddingGenerator _embeddingGenerator;
    private readonly double _threshold;

    public RetrievalService(
        IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> factory,
        IEmbeddingGenerator embeddingGenerator,
        double threshold = 0.45)
    {
        _factory = factory;
        _embeddingGenerator = embeddingGenerator;
        _threshold = threshold;
    }

    public async Task<long?> FindAliasesAsync(string query, EmbeddingSourceType sourceType, CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var queryVector = await _embeddingGenerator.EmbedQueryAsync(query, cancellationToken)
            .ConfigureAwait(false);

        var vector = new Vector(queryVector);

        var result = await db.Embeddings
            .Where(x =>
                x.Sourcetype == sourceType.ToString() &&
                x.Vector.CosineDistance(vector) <= _threshold)
            .OrderBy(x => x.Vector.CosineDistance(vector))
            .AsNoTracking()
            .Select(x => x.Sourceid)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return result == 0 ? null : result;
    }

    public async Task<List<EmbeddingRetrievalContent>> SemanticSearchAsync(
        string query, EmbeddingSourceType sourceType, int maxResults = 0, CancellationToken cancellationToken = default)
    {
        var queryVector = await _embeddingGenerator.EmbedQueryAsync(query, cancellationToken)
            .ConfigureAwait(false);
        return await SemanticSearchCoreAsync(sourceType, queryVector, maxResults, cancellationToken).ConfigureAwait(false);
    }

    public async Task<List<EmbeddingRetrievalContent>> SemanticSearchAsync(
        string query, EmbeddingSourceType sourceType, float[] queryVector, int maxResults = 0, CancellationToken cancellationToken = default)
        => await SemanticSearchCoreAsync(sourceType, queryVector, maxResults, cancellationToken).ConfigureAwait(false);

    private async Task<List<EmbeddingRetrievalContent>> SemanticSearchCoreAsync(
        EmbeddingSourceType sourceType, float[] queryVector, int maxResults, CancellationToken cancellationToken)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var vector = new Vector(queryVector);

        // No hard cosine cutoff — fetch the top-K nearest so recall is guaranteed;
        // precision comes from the reranker, not the raw cosine distance.
        var queryable = db.Embeddings
            .Where(x => x.Sourcetype == sourceType.ToString())
            .OrderBy(x => x.Vector.CosineDistance(vector))
            .AsNoTracking()
            .Select(x => new
            {
                SourceId = x.Sourceid,
                x.Content,
                Distance = x.Vector.CosineDistance(vector)
            });

        // Bound the candidate set (default 100) so an unbounded maxResults never
        // materializes the whole table.
        maxResults = maxResults > 0 ? maxResults : 100;
        queryable = queryable.Take(maxResults);

        var results = await queryable.ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return results
            .GroupBy(x => x.SourceId)
            .Select(g => g.MinBy(x => x.Distance)!)
            .Select(x => new EmbeddingRetrievalContent
            {
                SourceId = x.SourceId,
                Content = x.Content
            })
            .ToList();
    }

    public async Task<int> CountWithinThresholdAsync(string query, EmbeddingSourceType sourceType, CancellationToken cancellationToken = default)
    {
        var queryVector = await _embeddingGenerator.EmbedQueryAsync(query, cancellationToken)
            .ConfigureAwait(false);
        return await CountWithinThresholdCoreAsync(sourceType, queryVector, cancellationToken).ConfigureAwait(false);
    }

    public async Task<int> CountWithinThresholdAsync(string query, EmbeddingSourceType sourceType, float[] queryVector, CancellationToken cancellationToken = default)
        => await CountWithinThresholdCoreAsync(sourceType, queryVector, cancellationToken).ConfigureAwait(false);

    private async Task<int> CountWithinThresholdCoreAsync(EmbeddingSourceType sourceType, float[] queryVector, CancellationToken cancellationToken)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var vector = new Vector(queryVector);

        return await db.Embeddings
            .Where(x =>
                x.Sourcetype == sourceType.ToString() &&
                x.Vector.CosineDistance(vector) <= _threshold)
            .CountAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
