using IslamCopilot.Core.Models.DTOs;

namespace IslamCopilot.Core.Retrieval;

/// <summary>
/// Maximal Marginal Relevance filter for diversity-aware retrieval.
/// Ensures the top-N results are not all near-duplicates of each other.
/// </summary>
public static class MmrFilter
{
    /// <summary>
    /// Apply MMR to a reranked result set.
    /// </summary>
    /// <param name="results">Reranked results (most relevant first).</param>
    /// <param name="maxResults">Maximum number of results to keep.</param>
    /// <param name="lambda">Trade-off: 1.0 = pure relevance, 0.0 = pure diversity. Default 0.7.</param>
    public static List<EmbeddingRetrievalContent> Apply(
        List<EmbeddingRetrievalContent> results,
        int maxResults,
        double lambda = 0.7)
    {
        if (results.Count <= maxResults)
            return results;

        var selected = new List<EmbeddingRetrievalContent>(maxResults);
        var remaining = new List<EmbeddingRetrievalContent>(results);

        // First item is always the most relevant (index 0 from reranking)
        selected.Add(remaining[0]);
        remaining.RemoveAt(0);

        while (selected.Count < maxResults && remaining.Count > 0)
        {
            double bestScore = double.MinValue;
            int bestIndex = 0;

            for (int i = 0; i < remaining.Count; i++)
            {
                double relevance = 1.0 - (double)i / remaining.Count;
                double diversity = MinDiversity(selected, remaining[i]);
                double mmrScore = lambda * relevance + (1.0 - lambda) * diversity;

                if (mmrScore > bestScore)
                {
                    bestScore = mmrScore;
                    bestIndex = i;
                }
            }

            selected.Add(remaining[bestIndex]);
            remaining.RemoveAt(bestIndex);
        }

        return selected;
    }

    /// <summary>
    /// Diversity = 1.0 - max similarity to any already-selected item.
    /// Uses Jaccard similarity on word sets as a fast proxy.
    /// </summary>
    private static double MinDiversity(
        List<EmbeddingRetrievalContent> selected,
        EmbeddingRetrievalContent candidate)
    {
        var candidateWords = GetWordSet(candidate.Content);
        double maxSim = 0.0;

        foreach (var s in selected)
        {
            var selectedWords = GetWordSet(s.Content);
            double jaccard = JaccardSimilarity(candidateWords, selectedWords);
            if (jaccard > maxSim) maxSim = jaccard;
        }

        return 1.0 - maxSim;
    }

    private static HashSet<string> GetWordSet(string text)
    {
        return text.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                   .Select(w => w.ToLowerInvariant())
                   .ToHashSet();
    }

    private static double JaccardSimilarity(HashSet<string> a, HashSet<string> b)
    {
        if (a.Count == 0 && b.Count == 0) return 1.0;
        int intersection = a.Intersect(b).Count();
        int union = a.Union(b).Count();
        return union == 0 ? 0.0 : (double)intersection / union;
    }
}
