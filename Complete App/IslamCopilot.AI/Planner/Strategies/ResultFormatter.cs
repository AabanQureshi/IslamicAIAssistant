using IslamCopilot.AI.Models.DTOs;
using System.Text;

namespace IslamCopilot.AI.Planner.Strategies;

/// <summary>
/// Renders individual retrieval results (Ayah / Hadith / embedding chunk) in full, used by
/// the Categorized and Structured strategies for their top-N blocks. Kept in one place so
/// both strategies present content identically and citations match the rendered subset.
/// </summary>
internal static class ResultFormatter
{
    public static void AppendFullResult(StringBuilder sb, IKnowledgeContent item, int rank)
    {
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
}
