namespace IslamCopilot.ServiceContracts.Features.Knowledge
{
    /// <summary>
    /// Business model representing a hadith book collection.
    /// </summary>
    public class HadithBookBusinessModel
    {
        public long Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Author { get; set; }
    }
}
