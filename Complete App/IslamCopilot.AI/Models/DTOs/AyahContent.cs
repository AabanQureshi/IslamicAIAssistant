using System.Text;

namespace IslamCopilot.AI.Models.DTOs;

public sealed class AyahContent : IKnowledgeContent
{
    /// <summary>Source row id (the ayah id) — needed for hydration/identity.</summary>
    public long SourceId { get; init; }
    public int SurahNumber { get; init; }
    public string SurahName { get; init; } = string.Empty;
    public int AyahNumber { get; init; }
    public string Arabic { get; init; } = string.Empty;
    public string Translation { get; init; } = string.Empty;
    public string TranslationLanguage { get; init; } = string.Empty;
    public string? Tafsir { get; init; }

    public string BuildContext()
    {
        var sb = new StringBuilder();

        sb.AppendLine("========================================");
        sb.AppendLine("Source: Quran");
        sb.AppendLine();

        sb.AppendLine($"Surah Number : {SurahNumber}");
        sb.AppendLine($"Surah Name   : {SurahName}");
        sb.AppendLine($"Ayah Number  : {AyahNumber}");

        sb.AppendLine();
        sb.AppendLine("Arabic:");
        sb.AppendLine(Arabic);

        if (!string.IsNullOrWhiteSpace(Translation))
        {
            sb.AppendLine();
            sb.AppendLine($"Translation ({TranslationLanguage}):");
            sb.AppendLine(Translation);
        }

        if (!string.IsNullOrWhiteSpace(Tafsir))
        {
            sb.AppendLine();
            sb.AppendLine("Tafsir:");
            // Ibn Kathir tafsir can run thousands of words per ayah; with 30+ ayahs in
            // context that is the single biggest token risk. Cap the excerpt (the model
            // gets the thesis + the reference) and always keep Arabic + translation whole.
            sb.AppendLine(Tafsir.Length <= MaxTafsirChars ? Tafsir : Tafsir[..MaxTafsirChars] + "\n[…tafsir excerpt truncated for length]");
        }

        sb.AppendLine();
        sb.AppendLine("========================================");
        sb.AppendLine();

        return sb.ToString();
    }

    /// <summary>Upper bound (chars) for tafsir text emitted into the LLM context.</summary>
    private const int MaxTafsirChars = 2400;
}
