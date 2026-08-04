using IslamCopilot.AI.Models.DTOs;
using IslamCopilot.ServiceContracts.Features.AI.Chat;

namespace IslamCopilot.Server.DataServices.Features.AI.Chat;

/// <summary>
/// Formats retrieved content into user-facing citations
/// (e.g. "Surah Al-Baqarah 2:255", "Sahih al-Bukhari · 1 · Grade: Sahih").
/// </summary>
public static class CitationEngine
{
    public static IReadOnlyList<AiCitation> Build(IEnumerable<IKnowledgeContent> contents)
    {
        var citations = new List<AiCitation>();

        foreach (var content in contents)
        {
            switch (content)
            {
                case AyahContent ayah:
                    citations.Add(new AiCitation(
                        "Quran",
                        $"Surah {ayah.SurahName} {ayah.SurahNumber}:{ayah.AyahNumber}",
                        null));
                    break;

                case HadithContent hadith:
                    citations.Add(new AiCitation(
                        "Hadith",
                        $"{hadith.Book} · {hadith.HadithNumber}",
                        hadith.Grade));
                    break;
            }
        }

        return citations;
    }
}
