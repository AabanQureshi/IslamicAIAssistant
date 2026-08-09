using IslamCopilot.ServiceContracts.Features.Knowledge;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IslamCopilot.Server.DataServices.Controllers.Knowledge;

[ApiController]
[Route("api/knowledge")]
public class KnowledgeController : ControllerBase
{
    private readonly IKnowledgeDataService _knowledge;

    public KnowledgeController(IKnowledgeDataService knowledge)
    {
        _knowledge = knowledge;
    }

    [HttpGet("surahs")]
    public async Task<ActionResult<IReadOnlyList<SurahModel>>> GetSurahs(CancellationToken ct)
        => Ok(await _knowledge.GetSurahsAsync(ct));

    [HttpGet("surahs/{number}")]
    public async Task<ActionResult<SurahModel>> GetSurah(int number, CancellationToken ct)
    {
        var result = await _knowledge.GetSurahByNumberAsync(number, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("surahs/{surahNumber}/ayahs")]
    public async Task<ActionResult<IReadOnlyList<AyahModel>>> GetAyahs(int surahNumber, [FromQuery] string language = "en", CancellationToken ct = default)
        => Ok(await _knowledge.GetAyahsAsync(surahNumber, language, ct));

    [HttpGet("surahs/{surahNumber}/ayahs/{ayahNumber}")]
    public async Task<ActionResult<AyahModel>> GetAyah(int surahNumber, int ayahNumber, [FromQuery] string language = "en", CancellationToken ct = default)
    {
        var result = await _knowledge.GetAyahAsync(surahNumber, ayahNumber, language, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("surahs/{surahNumber}/ayahs/{ayahNumber}/metadata")]
    public async Task<ActionResult<AyahMetadataModel>> GetAyahMetadata(int surahNumber, int ayahNumber, CancellationToken ct)
    {
        var result = await _knowledge.GetAyahMetadataAsync(surahNumber, ayahNumber, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("hadith-books")]
    public async Task<ActionResult<IReadOnlyList<HadithBookModel>>> GetHadithBooks(CancellationToken ct)
        => Ok(await _knowledge.GetHadithBooksAsync(ct));

    [HttpGet("hadith-books/{bookId}/chapters")]
    public async Task<ActionResult<IReadOnlyList<HadithChapterModel>>> GetChapters(int bookId, CancellationToken ct)
        => Ok(await _knowledge.GetChaptersAsync(bookId, ct));

    [HttpGet("hadith-books/{bookId}/hadiths")]
    public async Task<ActionResult<IReadOnlyList<HadithModel>>> GetHadiths(int bookId, [FromQuery] int? chapterId, [FromQuery] string language = "en", CancellationToken ct = default)
        => Ok(await _knowledge.GetHadithsAsync(bookId, chapterId, language, ct));

    [HttpGet("hadith-books/{bookId}/hadiths/{hadithNumber}")]
    public async Task<ActionResult<HadithModel>> GetHadith(int bookId, string hadithNumber, [FromQuery] string language = "en", CancellationToken ct = default)
    {
        var result = await _knowledge.GetHadithAsync(bookId, hadithNumber, language, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("search/ayahs")]
    [Authorize]
    public async Task<ActionResult<IReadOnlyList<AyahSearchResult>>> SearchAyahs([FromQuery] string term, [FromQuery] string language = "en", [FromQuery] int limit = 8, CancellationToken ct = default)
        => Ok(await _knowledge.SearchAyahsAsync(term, language, limit, ct));

    [HttpGet("search/hadiths")]
    [Authorize]
    public async Task<ActionResult<IReadOnlyList<HadithSearchResult>>> SearchHadiths([FromQuery] string term, [FromQuery] string language = "en", [FromQuery] int limit = 8, CancellationToken ct = default)
        => Ok(await _knowledge.SearchHadithsAsync(term, language, limit, ct));
}
