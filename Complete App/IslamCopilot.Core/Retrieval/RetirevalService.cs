using IslamCopilot.Core.ChatClients;
using IslamCopilot.Core.Data;
using IslamCopilot.Core.Models.DTOs;
using IslamCopilot.Core.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Pgvector.EntityFrameworkCore;

namespace IslamCopilot.Core.Retrieval
{
    public class RetirevalService
    {
        private readonly IslamicDbContext _context;
        private readonly EmbeddingGenerator _embeddingGenerator;
        private const double threshold = 0.5;

        public RetirevalService(IslamicDbContext context, EmbeddingGenerator embeddingGenerator)
        {
            _context = context;
            _embeddingGenerator = embeddingGenerator;
        }
        public async Task<long?> FindAliasesAsync(string query, EmbeddingSourceType sourceType, CancellationToken cancellationToken = default)
        {
            var queryVector = await _embeddingGenerator.EmbedQueryAsync(query, cancellationToken)
                .ConfigureAwait(false);

            var vector = new Pgvector.Vector(queryVector);

            var result = await _context.Embeddings
                .Where(x =>
                    x.Sourcetype == sourceType.ToString() &&
                    x.Vector.CosineDistance(vector) <= threshold)
                .OrderBy(x => x.Vector.CosineDistance(vector))
                .AsNoTracking()
                .Select(x => x.Sourceid)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            return result == 0 ? null : result;
        }
        public async Task<List<EmbeddingRetrievalContent>> SemanticSearchAsync(string query, EmbeddingSourceType sourceType, int maxResults = 0, CancellationToken cancellationToken = default)
        {
            var queryVector = await _embeddingGenerator.EmbedQueryAsync(query, cancellationToken)
                .ConfigureAwait(false);

            var vector = new Pgvector.Vector(queryVector);

            var queryable = _context.Embeddings
                .Where(x =>
                    x.Sourcetype == sourceType.ToString() &&
                    x.Vector.CosineDistance(vector) <= threshold)
                .OrderBy(x => x.Vector.CosineDistance(vector))
                .AsNoTracking()
                .Select(x => new
                {
                    SourceId = x.Sourceid,
                    x.Content,
                    Distance = x.Vector.CosineDistance(vector)
                });

            if (maxResults > 0)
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

            var vector = new Pgvector.Vector(queryVector);

            return await _context.Embeddings
                .Where(x =>
                    x.Sourcetype == sourceType.ToString() &&
                    x.Vector.CosineDistance(vector) <= threshold)
                .CountAsync(cancellationToken)
                .ConfigureAwait(false);
        }
    }
}
