namespace IslamCopilot.ServiceContracts.Features.Knowledge
{
    /// <summary>
    /// Business model representing a single ayah (verse) in the Quran.
    /// </summary>
    public class AyahBusinessModel
    {
        public int SurahId { get; set; }
        public int AyahNumber { get; set; }
        public string Text { get; set; } = string.Empty;
        public string? Translation { get; set; }
        public string? Language { get; set; }
    }
}
