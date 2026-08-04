using IslamCopilot.AI.Models.DTOs;
using System.Text;

namespace IslamCopilot.AI.Planner.Strategies;

/// <summary>
/// Categorized strategy — 100-1000 results.
/// Shows the top-N most relevant results in FULL (not truncated) so the LLM
/// has real content to work with, then groups the rest as categorized counts
/// so the user knows what else is available.
/// </summary>
public sealed class CategorizedStrategy : IProcessingStrategy
{
    public ProcessingStrategy Type => ProcessingStrategy.Categorized;

    /// <summary>How many top overall results to show in full.</summary>
    private const int FullDetailCount = 10;

    /// <summary>Max groups to show in the categorized breakdown.</summary>
    private const int MaxGroups = 8;

    public string AssembleContext(
        string originalQuery,
        string elaboratedQuery,
        RetrievalResult rawRetrieval)
    {
        var sb = new StringBuilder();
        var contents = rawRetrieval.Contents.ToList();

        sb.AppendLine("========================================");
        sb.AppendLine("CONTEXT (Prioritized Results)");
        sb.AppendLine("========================================");
        sb.AppendLine();

        // ── Separate typed content so we can present it properly ──
        var ayahs = contents.OfType<AyahContent>().ToList();
        var hadiths = contents.OfType<HadithContent>().ToList();
        var semanticItems = contents.OfType<EmbeddingRetrievalContent>().ToList();
        int total = contents.Count;

        sb.AppendLine($"Total matches: {total}");
        sb.AppendLine($"Showing the {FullDetailCount} most relevant results in full below.");
        sb.AppendLine();

        // ── Show top N overall results in FULL, with type labels ──
        var topItems = contents.Take(FullDetailCount).ToList();
        int rank = 0;

        foreach (var item in topItems)
        {
            rank++;
            sb.AppendLine($"--- Result {rank} ---");

            switch (item)
            {
                case AyahContent ayah:
                    sb.AppendLine($"Source: Quran — Surah {ayah.SurahNumber} ({ayah.SurahName}), Ayah {ayah.AyahNumber}");
                    if (!string.IsNullOrWhiteSpace(ayah.Arabic))
                    {
                        sb.AppendLine("Arabic:");
                        sb.AppendLine(ayah.Arabic);
                    }
                    if (!string.IsNullOrWhiteSpace(ayah.Translation))
                    {
                        sb.AppendLine($"Translation ({ayah.TranslationLanguage}):");
                        sb.AppendLine(ayah.Translation);
                    }
                    if (!string.IsNullOrWhiteSpace(ayah.Tafsir))
                    {
                        sb.AppendLine("Tafsir:");
                        sb.AppendLine(ayah.Tafsir);
                    }
                    break;

                case HadithContent hadith:
                    sb.AppendLine($"Source: Hadith — {hadith.Book}, Hadith {hadith.HadithNumber}");
                    if (!string.IsNullOrWhiteSpace(hadith.ChapterTitle))
                        sb.AppendLine($"Chapter: {hadith.ChapterTitle}");
                    if (!string.IsNullOrWhiteSpace(hadith.Narrator))
                        sb.AppendLine($"Narrator: {hadith.Narrator}");
                    if (!string.IsNullOrWhiteSpace(hadith.Grade))
                        sb.AppendLine($"Grade: {hadith.Grade}");
                    if (!string.IsNullOrWhiteSpace(hadith.Arabic))
                    {
                        sb.AppendLine("Arabic:");
                        sb.AppendLine(hadith.Arabic);
                    }
                    if (!string.IsNullOrWhiteSpace(hadith.Translation))
                    {
                        sb.AppendLine($"Translation ({hadith.TranslationLanguage}):");
                        sb.AppendLine(hadith.Translation);
                    }
                    break;

                case EmbeddingRetrievalContent semantic:
                    sb.AppendLine(semantic.Content);
                    if (!string.IsNullOrWhiteSpace(semantic.Translation))
                    {
                        sb.AppendLine("Translation:");
                        sb.AppendLine(semantic.Translation);
                    }
                    break;
            }
            sb.AppendLine();
        }

        // ── Additional items beyond top N: show categorized breakdown ──
        var remaining = contents.Skip(FullDetailCount).ToList();
        if (remaining.Count > 0)
        {
            sb.AppendLine($"── Additional Results ({remaining.Count} more) ──");
            sb.AppendLine();

            // Group remaining ayahs by surah
            var ayahGroups = remaining
                .OfType<AyahContent>()
                .GroupBy(a => a.SurahNumber)
                .OrderByDescending(g => g.Count())
                .Take(MaxGroups)
                .ToList();

            if (ayahGroups.Count > 0)
            {
                sb.AppendLine("Quran — by Surah:");
                foreach (var group in ayahGroups)
                {
                    sb.AppendLine($"  • Surah {group.First().SurahNumber} ({group.First().SurahName}): {group.Count()} more verses");
                }
                sb.AppendLine();
            }

            // Group remaining hadiths by book
            var hadithGroups = remaining
                .OfType<HadithContent>()
                .GroupBy(h => h.Book)
                .OrderByDescending(g => g.Count())
                .Take(MaxGroups)
                .ToList();

            if (hadithGroups.Count > 0)
            {
                sb.AppendLine("Hadith — by Book:");
                foreach (var group in hadithGroups)
                {
                    sb.AppendLine($"  • {group.Key}: {group.Count()} more hadiths");
                }
                sb.AppendLine();
            }

            // Remaining semantic items (ungrouped count)
            int semanticRemaining = remaining.OfType<EmbeddingRetrievalContent>().Count();
            if (semanticRemaining > 0)
            {
                sb.AppendLine($"  • Semantic search: {semanticRemaining} additional matches");
                sb.AppendLine();
            }

            sb.AppendLine("Ask about a specific book, surah, or chapter above for more results.");
            sb.AppendLine();
        }

        // ── Direct single-surah reference: give the model the FULL surah, not just the
        //    top-N, so it can reference any ayah (e.g. Ayatul Kursi at 2:255). Compact
        //    listing ("N. <first 80 chars>") keeps the context size bounded.
        if (ayahs.Count > 0 && ayahs.All(a => a.SurahNumber == ayahs[0].SurahNumber))
        {
            sb.AppendLine("========================================");
            sb.AppendLine($"COMPLETE SURAH {ayahs[0].SurahNumber} ({ayahs[0].SurahName}) — {ayahs.Count} ayahs");
            sb.AppendLine("========================================");
            foreach (var ayah in ayahs.OrderBy(a => a.AyahNumber))
            {
                var excerpt = string.IsNullOrWhiteSpace(ayah.Translation)
                    ? string.Empty
                    : ayah.Translation.Length > 80 ? ayah.Translation[..80] + "…" : ayah.Translation;
                sb.AppendLine($"{ayah.AyahNumber}. {excerpt}");
            }
            sb.AppendLine();
        }

        sb.AppendLine("========================================");
        sb.AppendLine("USER QUERY");
        sb.AppendLine("========================================");
        sb.AppendLine($"Original Query   : {originalQuery}");
        sb.AppendLine($"Search Query     : {elaboratedQuery}");

        return sb.ToString();
    }
}
