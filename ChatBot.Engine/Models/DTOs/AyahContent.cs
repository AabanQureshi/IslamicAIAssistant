using ChatBot.Engine.Models.Entities;
using System.Text;

namespace ChatBot.Engine.Models.DTOs
{
    public sealed class AyahContent : IKnowledgeContent
    {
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
                sb.AppendLine(Tafsir);
            }

            sb.AppendLine();
            sb.AppendLine("========================================");
            sb.AppendLine();

            return sb.ToString();
        }
    }
}
