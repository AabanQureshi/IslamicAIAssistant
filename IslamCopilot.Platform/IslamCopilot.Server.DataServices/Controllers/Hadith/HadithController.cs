using IslamCopilot.Core.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IslamCopilot.Server.DataServices.Controllers.Hadith;

/// <summary>
/// API endpoints for browsing Hadith data: books, chapters, and individual hadiths.
/// </summary>
[ApiController]
[Route("api/hadith")]
public class HadithController : ControllerBase
{
    private readonly IDbContextFactory<IslamicDbContext> _dbContextFactory;

    public HadithController(IDbContextFactory<IslamicDbContext> dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    /// <summary>
    /// GET /api/hadith/books — list all hadith books.
    /// </summary>
    [HttpGet("books")]
    public async Task<IActionResult> GetBooks(CancellationToken cancellationToken)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var books = await context.Hadithbooks
                .OrderBy(b => b.Id)
                .Select(b => new
                {
                    b.Id,
                    b.Bookname,
                    b.Writername,
                    b.Writerdeath,
                    b.Slug,
                    b.Hadithscount,
                    b.Chapterscount
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            return Ok(books);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = "Failed to retrieve hadith books.", detail = ex.Message });
        }
    }

    /// <summary>
    /// GET /api/hadith/books/{bookId}/chapters — list chapters in a book.
    /// </summary>
    [HttpGet("books/{bookId:int}/chapters")]
    public async Task<IActionResult> GetChapters(int bookId, CancellationToken cancellationToken)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            // Verify the book exists
            var bookExists = await context.Hadithbooks
                .AnyAsync(b => b.Id == bookId, cancellationToken);

            if (!bookExists)
                return NotFound(new { error = $"Hadith book with ID {bookId} not found." });

            var chapters = await context.Hadithchapters
                .Where(c => c.Bookid == bookId)
                .OrderBy(c => c.Chapternumber)
                .Select(c => new
                {
                    c.Id,
                    c.Chapternumber,
                    c.Titleenglish,
                    c.Titleurdu,
                    c.Titlearabic
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            return Ok(chapters);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = $"Failed to retrieve chapters for book {bookId}.", detail = ex.Message });
        }
    }

    /// <summary>
    /// GET /api/hadith/{bookId}/{hadithNumber} — get a specific hadith with translation + grade.
    /// </summary>
    [HttpGet("{bookId:int}/{hadithNumber}")]
    public async Task<IActionResult> GetHadith(int bookId, string hadithNumber, [FromQuery] string? language, CancellationToken cancellationToken)
    {
        try
        {
            var langCode = ParseLanguageCode(language);

            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            var hadith = await context.Hadiths
                .Where(h => h.Bookid == bookId && h.Hadithnumber == hadithNumber)
                .Select(h => new
                {
                    h.Id,
                    Book = h.Book.Bookname,
                    Author = h.Book.Writername,
                    ChapterNumber = h.Chapter.Chapternumber,
                    ChapterTitle = h.Chapter.Titleenglish,
                    h.Hadithnumber,
                    h.Textarabic,
                    Translation = langCode == "ur" ? h.Texturdu
                                : langCode == "ar" ? h.Textarabic
                                : h.Textenglish,
                    Narrator = langCode == "ur" ? h.Narratorurdu
                             : langCode == "ar" ? h.Narratorarabic
                             : h.Narratorenglish,
                    TranslationLanguage = langCode,
                    h.Grade,
                    h.Volume
                })
                .AsNoTracking()
                .FirstOrDefaultAsync(cancellationToken);

            if (hadith is null)
                return NotFound(new { error = $"Hadith {hadithNumber} in book {bookId} not found." });

            return Ok(hadith);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = $"Failed to retrieve hadith {hadithNumber} from book {bookId}.", detail = ex.Message });
        }
    }

    /// <summary>
    /// Converts a language query parameter to the code used in the database.
    /// Defaults to English ("en") if not provided or unrecognized.
    /// </summary>
    private static string ParseLanguageCode(string? language)
    {
        if (string.IsNullOrWhiteSpace(language))
            return "en";

        return language.ToLowerInvariant() switch
        {
            "en" or "english" => "en",
            "ur" or "urdu" => "ur",
            "ar" or "arabic" => "ar",
            _ => "en"
        };
    }
}
