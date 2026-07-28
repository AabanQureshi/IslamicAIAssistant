namespace IslamCopilot.ServiceContracts.Features.Knowledge
{
    /// <summary>
    /// Business model representing a surah (chapter) in the Quran.
    /// </summary>
    public class SurahBusinessModel
    {
        public int Id { get; set; }
        public string NameArabic { get; set; } = string.Empty;
        public string NameEnglish { get; set; } = string.Empty;
        public int AyahCount { get; set; }
        public string? RevelationType { get; set; }
    }
}
