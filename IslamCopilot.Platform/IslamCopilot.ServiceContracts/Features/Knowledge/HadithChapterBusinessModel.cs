namespace IslamCopilot.ServiceContracts.Features.Knowledge
{
    /// <summary>
    /// Business model representing a chapter within a hadith book.
    /// </summary>
    public class HadithChapterBusinessModel
    {
        public long Id { get; set; }
        public long BookId { get; set; }
        public string Title { get; set; } = string.Empty;
    }
}
