using IslamCopilot.Core.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IslamCopilot.Server.DataServices.Controllers;

[ApiController]
[Route("api/hadith")]
public class HadithController : ControllerBase
{
    private readonly IslamicDbContext _db;

    public HadithController(IslamicDbContext db)
    {
        _db = db;
    }

    [HttpGet("books")]
    public async Task<ActionResult<List<HadithBookDto>>> GetBooks(CancellationToken cancellationToken)
    {
        var books = await _db.Hadithbooks
            .OrderBy(b => b.Id)
            .Select(b => new HadithBookDto
            {
                Id = b.Id,
                BookName = b.Bookname,
                WriterName = b.Writername,
                WriterDeath = b.Writerdeath,
                HadithsCount = b.Hadithscount,
                ChaptersCount = b.Chapterscount,
                Slug = b.Slug
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return Ok(books);
    }

    [HttpGet("books/{id:int}")]
    public async Task<ActionResult<HadithBookDetailDto>> GetBook(
        int id,
        CancellationToken cancellationToken)
    {
        var book = await _db.Hadithbooks
            .Where(b => b.Id == id)
            .Select(b => new HadithBookDetailDto
            {
                Id = b.Id,
                BookName = b.Bookname,
                WriterName = b.Writername,
                Slug = b.Slug,
                Chapters = b.Hadithchapters
                    .OrderBy(c => c.Chapternumber)
                    .Select(c => new HadithChapterDto
                    {
                        Id = c.Id,
                        ChapterNumber = c.Chapternumber,
                        TitleEnglish = c.Titleenglish,
                        TitleArabic = c.Titlearabic
                    }).ToList()
            })
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        if (book is null)
            return NotFound();

        return Ok(book);
    }

    [HttpGet("books/{bookId:int}/chapters/{chapterNumber:int}")]
    public async Task<ActionResult<List<HadithEntryDto>>> GetChapter(
        int bookId, int chapterNumber,
        CancellationToken cancellationToken)
    {
        var hadiths = await _db.Hadiths
            .Where(h => h.Bookid == bookId && h.Chapter.Chapternumber == chapterNumber)
            .OrderBy(h => h.Hadithnumber)
            .Select(h => new HadithEntryDto
            {
                Id = h.Id,
                HadithNumber = h.Hadithnumber,
                NarratorEnglish = h.Narratorenglish,
                TextEnglish = h.Textenglish,
                TextArabic = h.Textarabic,
                Grade = h.Grade
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return Ok(hadiths);
    }

    [HttpGet("search")]
    public async Task<ActionResult<List<HadithEntryDto>>> Search(
        [FromQuery] string? q,
        [FromQuery] int? bookId,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 20,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Hadiths.AsQueryable();

        if (bookId.HasValue)
            query = query.Where(h => h.Bookid == bookId.Value);

        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(h =>
                h.Textenglish!.Contains(q) ||
                h.Narratorenglish!.Contains(q));

        var results = await query
            .OrderBy(h => h.Bookid)
            .ThenBy(h => h.Hadithnumber)
            .Skip(skip)
            .Take(take)
            .Select(h => new HadithEntryDto
            {
                Id = h.Id,
                HadithNumber = h.Hadithnumber,
                NarratorEnglish = h.Narratorenglish,
                TextEnglish = h.Textenglish,
                TextArabic = h.Textarabic,
                Grade = h.Grade,
                BookName = h.Book.Bookname
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return Ok(results);
    }
}

public class HadithBookDto
{
    public int Id { get; set; }
    public string? BookName { get; set; }
    public string? WriterName { get; set; }
    public string? WriterDeath { get; set; }
    public int? HadithsCount { get; set; }
    public int? ChaptersCount { get; set; }
    public string? Slug { get; set; }
}

public class HadithBookDetailDto : HadithBookDto
{
    public List<HadithChapterDto> Chapters { get; set; } = [];
}

public class HadithChapterDto
{
    public int Id { get; set; }
    public int? ChapterNumber { get; set; }
    public string? TitleEnglish { get; set; }
    public string? TitleArabic { get; set; }
}

public class HadithEntryDto
{
    public long Id { get; set; }
    public string? HadithNumber { get; set; }
    public string? NarratorEnglish { get; set; }
    public string? TextEnglish { get; set; }
    public string? TextArabic { get; set; }
    public string? Grade { get; set; }
    public string? BookName { get; set; }
}