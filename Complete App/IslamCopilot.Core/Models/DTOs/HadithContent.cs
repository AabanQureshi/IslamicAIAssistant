using System.Text;

namespace IslamCopilot.Core.Models.DTOs
{
    public sealed class HadithContent : IKnowledgeContent
    {
        public string Book { get; init; } = string.Empty;
        public string Author { get; init; } = string.Empty;
        public string ChapterTitle { get; init; } = string.Empty;
        public string HadithNumber { get; init; } = string.Empty;
        public string Arabic { get; init; } = string.Empty;
        public string Translation { get; init; } = string.Empty;
        public string TranslationLanguage { get; init; } = string.Empty;
        public string? Grade { get; init; }
        public int? BookId { get; init; }
        public int? ChapterId { get; init; }
        public string? Narrator { get; init; }

        public string BuildContext()
        {
            var sb = new StringBuilder();

            sb.AppendLine("========================================");
            sb.AppendLine("Source: Hadith");
            sb.AppendLine();

            sb.AppendLine($"Book          : {Book}");
            sb.AppendLine($"Author        : {Author}");
            sb.AppendLine($"Chapter       : {ChapterTitle}");
            sb.AppendLine($"Hadith Number : {HadithNumber}");

            if (!string.IsNullOrWhiteSpace(Narrator))
                sb.AppendLine($"Narrator      : {Narrator}");

            sb.AppendLine();
            sb.AppendLine("Arabic:");
            sb.AppendLine(Arabic);

            if (!string.IsNullOrWhiteSpace(Translation))
            {
                sb.AppendLine();
                sb.AppendLine($"Translation ({TranslationLanguage}):");
                sb.AppendLine(Translation);
            }

            if (!string.IsNullOrWhiteSpace(Grade))
            {
                sb.AppendLine();
                sb.AppendLine($"Grade: {Grade}");
            }

            sb.AppendLine();
            sb.AppendLine("========================================");
            sb.AppendLine();

            return sb.ToString();
        }
    }
}
