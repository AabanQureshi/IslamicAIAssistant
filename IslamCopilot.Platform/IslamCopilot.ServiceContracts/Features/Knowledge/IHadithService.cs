namespace IslamCopilot.ServiceContracts.Features.Knowledge
{
    /// <summary>
    /// Service contract for retrieving Hadith content (books, chapters, and individual hadiths).
    /// </summary>
    public interface IHadithService
    {
        Task<List<HadithBookBusinessModel>> GetBooksAsync();
        Task<List<HadithChapterBusinessModel>> GetChaptersAsync(long bookId);
        Task<HadithBusinessModel?> GetHadithAsync(long bookId, long hadithNumber, string? language);
    }
}
