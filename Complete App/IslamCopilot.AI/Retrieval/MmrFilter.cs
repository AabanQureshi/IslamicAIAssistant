using IslamCopilot.AI.Models.DTOs;

namespace IslamCopilot.AI.Retrieval;

/// <summary>
/// Maximal Marginal Relevance filter for diversity-aware retrieval.
/// Ensures the top-N results are not all near-duplicates of each other.
/// Operates on the hydrated DTOs (AyahContent/HadithContent/EmbeddingRetrievalContent)
/// so diversity is computed on the real content, not raw embedding chunks.
/// </summary>
public static class MmrFilter
{
    /// <summary>
    /// Apply MMR to a reranked result set of hydrated content DTOs.
    /// </summary>
    /// <param name="results">Reranked results (most relevant first).</param>
    /// <param name="maxResults">Maximum number of results to keep.</param>
    /// <param name="lambda">Trade-off: 1.0 = pure relevance, 0.0 = pure diversity. Default 0.7.</param>
    public static List<IKnowledgeContent> Apply(
        List<IKnowledgeContent> results,
        int maxResults,
        double lambda = 0.7)
    {
        if (results.Count <= maxResults)
            return results;

        var selected = new List<IKnowledgeContent>(maxResults);
        var remaining = new List<IKnowledgeContent>(results);

        // First item is always the most relevant (index 0 from reranking)
        selected.Add(remaining[0]);
        remaining.RemoveAt(0);

        // Normalize reranker logits to [0,1] once so they combine with diversity.
        // Falls back to a position proxy when items carry no Score (non-reranked paths).
        var scored = results.OfType<EmbeddingRetrievalContent>().Select(r => r.Score).ToList();
        double min = scored.Count > 0 ? scored.Min() : 0;
        double max = scored.Count > 0 ? scored.Max() : 1;
        double range = max - min;

        while (selected.Count < maxResults && remaining.Count > 0)
        {
            double bestScore = double.MinValue;
            int bestIndex = 0;

            for (int i = 0; i < remaining.Count; i++)
            {
                double relevance = remaining[i] is EmbeddingRetrievalContent e && range > 0
                    ? (e.Score - min) / range
                    : 1.0 - (double)i / remaining.Count;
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
    /// Uses Jaccard similarity on word sets as a fast proxy over the
    /// content's most meaningful text (translation, then Arabic).
    /// </summary>
    private static double MinDiversity(
        List<IKnowledgeContent> selected,
        IKnowledgeContent candidate)
    {
        var candidateWords = GetWordSet(GetComparableText(candidate));
        double maxSim = 0.0;

        foreach (var s in selected)
        {
            var selectedWords = GetWordSet(GetComparableText(s));
            double jaccard = JaccardSimilarity(candidateWords, selectedWords);
            if (jaccard > maxSim) maxSim = jaccard;
        }

        return 1.0 - maxSim;
    }

    private static string GetComparableText(IKnowledgeContent content)
        => content switch
        {
            AyahContent ayah => ayah.Translation,
            HadithContent hadith => hadith.Translation,
            EmbeddingRetrievalContent semantic => semantic.Content,
            _ => string.Empty
        };

    private static HashSet<string> GetWordSet(string? text)
    {
        // Translation is nullable on AyahContent/HadithContent — treat a null or
        // blank comparable text as an empty word set rather than crashing on Split.
        if (string.IsNullOrWhiteSpace(text))
            return [];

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
