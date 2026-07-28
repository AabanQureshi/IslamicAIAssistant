namespace IslamCopilot.ServiceContracts.Features.Knowledge
{
    /// <summary>
    /// Service contract for retrieving Quran content (surahs and ayahs).
    /// </summary>
    public interface IQuranService
    {
        Task<List<SurahBusinessModel>> GetSurahsAsync();
        Task<SurahBusinessModel?> GetSurahAsync(int surahId);
        Task<AyahBusinessModel?> GetAyahAsync(int surahId, int ayahNumber, string? language);
    }
}
