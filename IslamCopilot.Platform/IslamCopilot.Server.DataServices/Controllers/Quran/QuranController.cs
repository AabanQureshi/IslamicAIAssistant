using IslamCopilot.Core.Data;
using IslamCopilot.Core.Extensions;
using IslamCopilot.Core.Models.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IslamCopilot.Server.DataServices.Controllers.Quran;

/// <summary>
/// API endpoints for browsing Quran data: surahs, ayahs, translations, tafsir, and juz.
/// </summary>
[ApiController]
[Route("api/quran")]
public class QuranController : ControllerBase
{
    private readonly IDbContextFactory<IslamicDbContext> _dbContextFactory;

    public QuranController(IDbContextFactory<IslamicDbContext> dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    /// <summary>
    /// GET /api/quran/surahs — list all surahs.
    /// </summary>
    [HttpGet("surahs")]
    public async Task<IActionResult> GetSurahs(CancellationToken cancellationToken)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var surahs = await context.Surahs
                .OrderBy(s => s.Number)
                .Select(s => new
                {
                    s.Id,
                    s.Number,
                    s.Nametransliteration,
                    s.Nameenglish,
                    s.Namearabic,
                    s.Revelationtype,
                    s.Revelationorder,
                    s.Totalayahs,
                    s.Rukus
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            return Ok(surahs);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = "Failed to retrieve surah list.", detail = ex.Message });
        }
    }

    /// <summary>
    /// GET /api/quran/surahs/{surahId} — get a surah with all its ayahs (Arabic + translations).
    /// </summary>
    [HttpGet("surahs/{surahId:int}")]
    public async Task<IActionResult> GetSurah(int surahId, [FromQuery] string? language, CancellationToken cancellationToken)
    {
        try
        {
            var langCode = ParseLanguageCode(language);

            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var surah = await context.Surahs
                .Where(s => s.Number == surahId)
                .Select(s => new
                {
                    s.Id,
                    s.Number,
                    s.Nametransliteration,
                    s.Nameenglish,
                    s.Namearabic,
                    s.Revelationtype,
                    s.Revelationorder,
                    s.Totalayahs,
                    s.Rukus,
                    Ayahs = s.Ayahs
                        .OrderBy(a => a.Ayahnumber)
                        .Select(a => new
                        {
                            a.Ayahnumber,
                            a.Textarabic,
                            Translation = a.Translations
                                .Where(t => t.Language == langCode)
                                .Select(t => t.Text)
                                .FirstOrDefault(),
                            Tafsir = a.Tafsirs
                                .Where(t => t.Language == langCode)
                                .Select(t => t.Text)
                                .FirstOrDefault(),
                            a.Juznumber,
                            a.Manzil,
                            a.Rukunumber,
                            a.Hizbquarter,
                            a.Sajda,
                            a.Sajdatype
                        })
                        .ToList()
                })
                .AsNoTracking()
                .FirstOrDefaultAsync(cancellationToken);

            if (surah is null)
                return NotFound(new { error = $"Surah {surahId} not found." });

            return Ok(surah);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = $"Failed to retrieve Surah {surahId}.", detail = ex.Message });
        }
    }

    /// <summary>
    /// GET /api/quran/ayahs/{surahId}/{ayahNumber} — get a specific ayah with translation + tafsir.
    /// </summary>
    [HttpGet("ayahs/{surahId:int}/{ayahNumber:int}")]
    public async Task<IActionResult> GetAyah(int surahId, int ayahNumber, [FromQuery] string? language, CancellationToken cancellationToken)
    {
        try
        {
            var langCode = ParseLanguageCode(language);

            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var ayah = await context.Ayahs
                .Where(a => a.Surah.Number == surahId && a.Ayahnumber == ayahNumber)
                .Select(a => new
                {
                    SurahNumber = a.Surah.Number,
                    SurahName = a.Surah.Nametransliteration,
                    a.Ayahnumber,
                    a.Textarabic,
                    Translation = a.Translations
                        .Where(t => t.Language == langCode)
                        .Select(t => t.Text)
                        .FirstOrDefault(),
                    Tafsir = a.Tafsirs
                        .Where(t => t.Language == langCode)
                        .Select(t => t.Text)
                        .FirstOrDefault(),
                    Metadata = new
                    {
                        a.Juznumber,
                        a.Manzil,
                        a.Rukunumber,
                        a.Hizbquarter,
                        a.Sajda,
                        a.Sajdatype
                    }
                })
                .AsNoTracking()
                .FirstOrDefaultAsync(cancellationToken);

            if (ayah is null)
                return NotFound(new { error = $"Ayah {ayahNumber} of Surah {surahId} not found." });

            return Ok(ayah);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = $"Failed to retrieve Ayah {ayahNumber} of Surah {surahId}.", detail = ex.Message });
        }
    }

    /// <summary>
    /// GET /api/quran/juz/{juzNumber} — get all ayahs in a juz.
    /// </summary>
    [HttpGet("juz/{juzNumber:int}")]
    public async Task<IActionResult> GetJuz(int juzNumber, [FromQuery] string? language, CancellationToken cancellationToken)
    {
        try
        {
            var langCode = ParseLanguageCode(language);

            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var ayahs = await context.Ayahs
                .Where(a => a.Juznumber == juzNumber)
                .OrderBy(a => a.Surah.Number)
                .ThenBy(a => a.Ayahnumber)
                .Select(a => new
                {
                    SurahNumber = a.Surah.Number,
                    SurahName = a.Surah.Nametransliteration,
                    a.Ayahnumber,
                    a.Textarabic,
                    Translation = a.Translations
                        .Where(t => t.Language == langCode)
                        .Select(t => t.Text)
                        .FirstOrDefault(),
                    Tafsir = a.Tafsirs
                        .Where(t => t.Language == langCode)
                        .Select(t => t.Text)
                        .FirstOrDefault(),
                    a.Manzil,
                    a.Rukunumber,
                    a.Hizbquarter,
                    a.Sajda
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            if (ayahs.Count == 0)
                return NotFound(new { error = $"No ayahs found for Juz {juzNumber}." });

            return Ok(new { juz = juzNumber, totalAyahs = ayahs.Count, ayahs });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = $"Failed to retrieve Juz {juzNumber}.", detail = ex.Message });
        }
    }

    /// <summary>
    /// Converts a language query parameter (e.g. "en", "ur", "ar") to the code used in the database.
    /// Defaults to English ("en") if not provided or unrecognized.
    /// </summary>
    private static string ParseLanguageCode(string? language)
    {
        if (string.IsNullOrWhiteSpace(language))
            return "en";

        // Accept both full names ("English") and codes ("en")
        return language.ToLowerInvariant() switch
        {
            "en" or "english" => "en",
            "ur" or "urdu" => "ur",
            "ar" or "arabic" => "ar",
            _ => "en"
        };
    }
}
