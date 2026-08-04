using IslamCopilot.AI.Models.DTOs;
using System.Text;

namespace IslamCopilot.AI.Planner.Strategies;

/// <summary>
/// Structured strategy — 1000+ results.
/// Shows aggregate statistics only (breakdown by source, top categories)
/// and guides the LLM to tell the user how to narrow down.
/// Never dumps individual results into context.
/// </summary>
public sealed class StructuredStrategy : IProcessingStrategy
{
    public ProcessingStrategy Type => ProcessingStrategy.Structured;

    private const int TopCategories = 5;

    public string AssembleContext(
        string originalQuery,
        string elaboratedQuery,
        RetrievalResult rawRetrieval)
    {
        var sb = new StringBuilder();
        var contents = rawRetrieval.Contents.ToList();
        // Report the estimated total (from the resource estimator), not the bounded fetch —
        // otherwise a 1500-hit query is described as a handful of results.
        int totalCount = rawRetrieval.TotalCount ?? contents.Count;

        sb.AppendLine("========================================");
        sb.AppendLine("CONTEXT (Aggregate Results)");
        sb.AppendLine("========================================");
        sb.AppendLine();
        sb.AppendLine($"Total matches: ~{totalCount} passages across Quran and Hadith");
        sb.AppendLine();
        sb.AppendLine("Too many results to display directly. Below is a structured summary.");
        sb.AppendLine();

        // Breakdown by source type
        int ayahCount = contents.OfType<AyahContent>().Count();
        int hadithCount = contents.OfType<HadithContent>().Count();
        int semanticCount = contents.OfType<EmbeddingRetrievalContent>().Count();

        sb.AppendLine("── Breakdown by Source ──");
        sb.AppendLine();
        if (ayahCount > 0) sb.AppendLine($"  Quran verses: {ayahCount} passages");
        if (hadithCount > 0) sb.AppendLine($"  Hadiths: {hadithCount} passages");
        if (semanticCount > 0) sb.AppendLine($"  Semantic matches: {semanticCount} passages");
        sb.AppendLine();

        // Top surahs
        var topSurahs = contents
            .OfType<AyahContent>()
            .GroupBy(a => a.SurahNumber)
            .Select(g => (Number: g.Key, Name: g.First().SurahName, Count: g.Count()))
            .OrderByDescending(x => x.Count)
            .Take(TopCategories)
            .ToList();

        if (topSurahs.Count > 0)
        {
            sb.AppendLine("── Top Surahs with Matches ──");
            foreach (var s in topSurahs)
                sb.AppendLine($"  {s.Number}. {s.Name} ({s.Count} verses)");
            sb.AppendLine();
        }

        // Top hadith books
        var topBooks = contents
            .OfType<HadithContent>()
            .GroupBy(h => h.Book)
            .Select(g => (Book: g.Key, Count: g.Count()))
            .OrderByDescending(x => x.Count)
            .Take(TopCategories)
            .ToList();

        if (topBooks.Count > 0)
        {
            sb.AppendLine("── Top Hadith Books with Matches ──");
            foreach (var b in topBooks)
                sb.AppendLine($"  {b.Book} ({b.Count} hadiths)");
            sb.AppendLine();
        }

        // Guidance for narrowing
        sb.AppendLine("── To Narrow Results ──");
        sb.AppendLine();
        sb.AppendLine("Guide the user to narrow by:");
        if (ayahCount > 0)
        {
            sb.AppendLine("  • Specifying a specific Surah number or name");
            sb.AppendLine("  • Specifying a specific Ayah number");
        }
        if (hadithCount > 0)
        {
            sb.AppendLine("  • Specifying a Hadith book (e.g. \"from Sahih al-Bukhari\")");
            sb.AppendLine("  • Specifying a chapter or topic");
            sb.AppendLine("  • Specifying narrator or scholar");
        }
        sb.AppendLine("  • Adding more specific terms to the query");
        sb.AppendLine("  • Asking for a specific language (Urdu, Arabic)");
        sb.AppendLine();

        sb.AppendLine("========================================");
        sb.AppendLine("USER QUERY");
        sb.AppendLine("========================================");
        sb.AppendLine($"Original Query   : {originalQuery}");
        sb.AppendLine($"Search Query     : {elaboratedQuery}");
        sb.AppendLine();
        sb.AppendLine("Note: Individual result details are omitted due to the large volume. Use the narrowing suggestions above.");

        return sb.ToString();
    }
}
