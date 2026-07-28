namespace IslamCopilot.ServiceContracts.Features.Knowledge
{
    /// <summary>
    /// Business model representing a single hadith.
    /// </summary>
    public class HadithBusinessModel
    {
        public long Id { get; set; }
        public long BookId { get; set; }
        public long ChapterId { get; set; }
        public long HadithNumber { get; set; }
        public string Text { get; set; } = string.Empty;
        public string? Translation { get; set; }
        public string? Language { get; set; }
    }
}
