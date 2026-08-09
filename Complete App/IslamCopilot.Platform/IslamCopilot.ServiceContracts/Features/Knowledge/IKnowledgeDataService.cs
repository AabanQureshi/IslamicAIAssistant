namespace IslamCopilot.ServiceContracts.Features.Knowledge;

public interface IKnowledgeDataService
{
    // ── Surahs ──
    Task<IReadOnlyList<SurahModel>> GetSurahsAsync(CancellationToken ct);
    Task<SurahModel?> GetSurahByNumberAsync(int number, CancellationToken ct);

    // ── Ayahs ──
    Task<IReadOnlyList<AyahModel>> GetAyahsAsync(int surahNumber, string language, CancellationToken ct);
    Task<AyahModel?> GetAyahAsync(int surahNumber, int ayahNumber, string language, CancellationToken ct);
    Task<AyahMetadataModel?> GetAyahMetadataAsync(int surahNumber, int ayahNumber, CancellationToken ct);

    // ── Hadith books / chapters ──
    Task<IReadOnlyList<HadithBookModel>> GetHadithBooksAsync(CancellationToken ct);
    Task<IReadOnlyList<HadithChapterModel>> GetChaptersAsync(int bookId, CancellationToken ct);

    // ── Hadiths ──
    Task<IReadOnlyList<HadithModel>> GetHadithsAsync(int bookId, int? chapterId, string language, CancellationToken ct);
    Task<HadithModel?> GetHadithAsync(int bookId, string hadithNumber, string language, CancellationToken ct);

    // ── Whole-corpus search ──
    Task<IReadOnlyList<AyahSearchResult>> SearchAyahsAsync(string term, string language, int limit, CancellationToken ct = default);
    Task<IReadOnlyList<HadithSearchResult>> SearchHadithsAsync(string term, string language, int limit, CancellationToken ct = default);
}
