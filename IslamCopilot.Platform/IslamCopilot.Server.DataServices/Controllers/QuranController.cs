using IslamCopilot.Core.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IslamCopilot.Server.DataServices.Controllers;

[ApiController]
[Route("api/quran")]
public class QuranController : ControllerBase
{
    private readonly IslamicDbContext _db;

    public QuranController(IslamicDbContext db)
    {
        _db = db;
    }

    [HttpGet("surahs")]
    public async Task<ActionResult<List<SurahDto>>> GetSurahs(CancellationToken cancellationToken)
    {
        var surahs = await _db.Surahs
            .OrderBy(s => s.Number)
            .Select(s => new SurahDto
            {
                Id = s.Id,
                Number = s.Number,
                NameArabic = s.Namearabic,
                NameEnglish = s.Nameenglish,
                NameTransliteration = s.Nametransliteration,
                RevelationType = s.Revelationtype,
                TotalAyahs = s.Totalayahs
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return Ok(surahs);
    }

    [HttpGet("surahs/{number:int}")]
    public async Task<ActionResult<SurahDetailDto>> GetSurah(
        int number,
        [FromQuery] string language = "en",
        CancellationToken cancellationToken = default)
    {
        var surah = await _db.Surahs
            .Where(s => s.Number == number)
            .Select(s => new SurahDetailDto
            {
                Id = s.Id,
                Number = s.Number,
                NameArabic = s.Namearabic,
                NameEnglish = s.Nameenglish,
                NameTransliteration = s.Nametransliteration,
                RevelationType = s.Revelationtype,
                RevelationOrder = s.Revelationorder,
                TotalAyahs = s.Totalayahs,
                Rukus = s.Rukus
            })
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        if (surah is null)
            return NotFound();

        var ayahs = await _db.Ayahs
            .Where(a => a.Surah.Number == number)
            .OrderBy(a => a.Ayahnumber)
            .Select(a => new AyahDto
            {
                Id = a.Id,
                Number = a.Ayahnumber,
                Arabic = a.Textarabic,
                Translation = a.Translations
                    .Where(t => t.Language == language)
                    .Select(t => t.Text)
                    .FirstOrDefault(),
                JuzNumber = a.Juznumber,
                HizbQuarter = a.Hizbquarter
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        surah.Ayahs = ayahs;
        return Ok(surah);
    }

    [HttpGet("surahs/{surahNumber:int}/ayahs/{ayahNumber:int}")]
    public async Task<ActionResult<AyahDetailDto>> GetAyah(
        int surahNumber, int ayahNumber,
        [FromQuery] string language = "en",
        CancellationToken cancellationToken = default)
    {
        var ayah = await _db.Ayahs
            .Where(a => a.Surah.Number == surahNumber && a.Ayahnumber == ayahNumber)
            .Select(a => new AyahDetailDto
            {
                Id = a.Id,
                SurahNumber = a.Surah.Number,
                SurahName = a.Surah.Nameenglish,
                AyahNumber = a.Ayahnumber,
                Arabic = a.Textarabic,
                Translation = a.Translations
                    .Where(t => t.Language == language)
                    .Select(t => t.Text)
                    .FirstOrDefault(),
                Tafsir = a.Tafsirs
                    .Where(t => t.Language == language)
                    .Select(t => t.Text)
                    .FirstOrDefault(),
                JuzNumber = a.Juznumber,
                Manzil = a.Manzil,
                RukuNumber = a.Rukunumber,
                HizbQuarter = a.Hizbquarter,
                Sajda = a.Sajda,
                SajdaType = a.Sajdatype
            })
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        if (ayah is null)
            return NotFound();

        return Ok(ayah);
    }

    [HttpGet("juz/{juzNumber:int}")]
    public async Task<ActionResult<List<AyahDto>>> GetJuz(
        int juzNumber,
        [FromQuery] string language = "en",
        CancellationToken cancellationToken = default)
    {
        var ayahs = await _db.Ayahs
            .Where(a => a.Juznumber == juzNumber)
            .OrderBy(a => a.Surah.Number)
            .ThenBy(a => a.Ayahnumber)
            .Select(a => new AyahDto
            {
                Id = a.Id,
                Number = a.Ayahnumber,
                Arabic = a.Textarabic,
                SurahNumber = a.Surah.Number,
                SurahName = a.Surah.Nameenglish,
                Translation = a.Translations
                    .Where(t => t.Language == language)
                    .Select(t => t.Text)
                    .FirstOrDefault(),
                JuzNumber = a.Juznumber
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return Ok(ayahs);
    }
}

public class SurahDto
{
    public int Id { get; set; }
    public int Number { get; set; }
    public string? NameArabic { get; set; }
    public string? NameEnglish { get; set; }
    public string? NameTransliteration { get; set; }
    public string? RevelationType { get; set; }
    public int? TotalAyahs { get; set; }
}

public class SurahDetailDto : SurahDto
{
    public int? RevelationOrder { get; set; }
    public int? Rukus { get; set; }
    public List<AyahDto> Ayahs { get; set; } = [];
}

public class AyahDto
{
    public long Id { get; set; }
    public int Number { get; set; }
    public string? Arabic { get; set; }
    public string? Translation { get; set; }
    public int? SurahNumber { get; set; }
    public string? SurahName { get; set; }
    public int? JuzNumber { get; set; }
    public int? HizbQuarter { get; set; }
}

public class AyahDetailDto
{
    public long Id { get; set; }
    public int? SurahNumber { get; set; }
    public string? SurahName { get; set; }
    public int AyahNumber { get; set; }
    public string? Arabic { get; set; }
    public string? Translation { get; set; }
    public string? Tafsir { get; set; }
    public int JuzNumber { get; set; }
    public int? Manzil { get; set; }
    public int RukuNumber { get; set; }
    public int HizbQuarter { get; set; }
    public bool Sajda { get; set; }
    public string? SajdaType { get; set; }
}