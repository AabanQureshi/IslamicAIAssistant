using ChatBot.Engine.ChatClients;
using ChatBot.Engine.Data;
using ChatBot.Engine.Models.DTOs;
using ChatBot.Engine.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Pgvector.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace ChatBot.Engine.Retrieval
{
    public class RetirevalService
    {
        private readonly IslamicDbContext _context;
        private readonly EmbeddingGenerator _embeddingGenerator;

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
                    x.Vector.CosineDistance(vector) <= 0.4)
                .OrderBy(x => x.Vector.CosineDistance(vector))
                .AsNoTracking()
                .Select(x => x.Sourceid)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            return result == 0 ? null : result;
        }
        public async Task<List<EmbeddingRetrievalContent>> SemanticSearchAsync(string query, EmbeddingSourceType sourceType, int topK = 10, CancellationToken cancellationToken = default)
        {
            var queryVector = await _embeddingGenerator.EmbedQueryAsync(query, cancellationToken)
                .ConfigureAwait(false);

            var vector = new Pgvector.Vector(queryVector);

            var results = await _context.Embeddings
                .Where(x =>
                    x.Sourcetype == sourceType.ToString() &&
                    x.Vector.CosineDistance(vector) <= 0.4)
                .OrderBy(x => x.Vector.CosineDistance(vector))
                .Take(topK * 3)
                .AsNoTracking()
                .Select(x => new
                {
                    SourceId = x.Sourceid,
                    x.Content,
                    Distance = x.Vector.CosineDistance(vector)
                })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            return results
                .GroupBy(x => x.SourceId)
                .Select(g => g.MinBy(x => x.Distance)!)
                .Take(topK)
                .Select(x => new EmbeddingRetrievalContent
                {
                    SourceId = x.SourceId,
                    Content = x.Content
                })
                .ToList();
        }
    }
}
