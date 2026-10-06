using IslamCopilot.Server.Data.EF;
using IslamCopilot.ServiceContracts.Features.UserContent;
using Microsoft.EntityFrameworkCore;

namespace IslamCopilot.Server.DataServices.Features.UserContent;

/// <summary>
/// User-scoped CRUD for bookmarks, favorites, reading progress and feedback.
/// Everything is scoped by userId passed from the authenticated principal.
/// </summary>
public class UserContentServerDataService : IUserContentDataService
{
    private readonly IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> _factory;

    public UserContentServerDataService(IDbContextFactory<IslamCopilot.Server.Data.Data.IslamCopilotDbContext> factory)
    {
        _factory = factory;
    }

    // ── Bookmarks ──
    public async Task<IReadOnlyList<BookmarkModel>> GetBookmarksAsync(string userId, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Bookmarks
            .Where(b => b.UserId == userId && !b.IsDeleted)
            .OrderByDescending(b => b.CreatedAt)
            .Select(b => new BookmarkModel
            {
                Id = b.Id,
                ContentType = b.ContentType,
                SourceId = b.SourceId,
                Reference = b.Reference,
                CreatedAt = b.CreatedAt
            })
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<BookmarkModel> AddBookmarkAsync(string userId, BookmarkRequest request, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        // Idempotent add. The (UserId, ContentType, SourceId) unique index is unfiltered and
        // deletes are soft, so a re-add after a remove would violate the key and throw
        // DbUpdateException. Resurrect the prior row (deleted or not) instead of inserting.
        var bookmark = await db.Bookmarks
            .FirstOrDefaultAsync(b =>
                b.UserId == userId &&
                b.ContentType == request.ContentType &&
                b.SourceId == request.SourceId, ct);

        if (bookmark is null)
        {
            bookmark = new Bookmark
            {
                UserId = userId,
                ContentType = request.ContentType,
                SourceId = request.SourceId,
                Reference = request.Reference,
                CreatedBy = userId
            };
            db.Bookmarks.Add(bookmark);
        }
        else
        {
            bookmark.IsDeleted = false;
            bookmark.Reference = request.Reference;
            bookmark.UpdatedAt = DateTime.UtcNow;
            bookmark.UpdatedBy = userId;
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Concurrent add: a double-click or a second circuit passed the null check above
            // and both hit the unique (UserId, ContentType, SourceId) index. Detach the failed
            // insert and return the row the other request just committed instead of crashing.
            db.Entry(bookmark).State = EntityState.Detached;
            bookmark = await db.Bookmarks.FirstOrDefaultAsync(b =>
                    b.UserId == userId &&
                    b.ContentType == request.ContentType &&
                    b.SourceId == request.SourceId, ct)
                ?? throw new InvalidOperationException("Could not save the bookmark.");
        }

        return new BookmarkModel
        {
            Id = bookmark.Id,
            ContentType = bookmark.ContentType,
            SourceId = bookmark.SourceId,
            Reference = bookmark.Reference,
            CreatedAt = bookmark.CreatedAt
        };
    }

    public async Task DeleteBookmarkAsync(string userId, string id, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var entity = await db.Bookmarks
            .FirstOrDefaultAsync(b => b.Id == id && b.UserId == userId && !b.IsDeleted, ct);
        if (entity is null) return;
        entity.IsDeleted = true;
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedBy = userId;
        await db.SaveChangesAsync(ct);
    }

    // ── Favorites ──
    public async Task<IReadOnlyList<FavoriteModel>> GetFavoritesAsync(string userId, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Favorites
            .Where(f => f.UserId == userId && !f.IsDeleted)
            .OrderByDescending(f => f.CreatedAt)
            .Select(f => new FavoriteModel
            {
                Id = f.Id,
                ContentType = f.ContentType,
                SourceId = f.SourceId,
                CreatedAt = f.CreatedAt
            })
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<FavoriteModel> AddFavoriteAsync(string userId, FavoriteRequest request, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        // Idempotent add — see AddBookmarkAsync: the unfiltered unique index + soft delete
        // would otherwise throw DbUpdateException on a re-add after a remove.
        var favorite = await db.Favorites
            .FirstOrDefaultAsync(f =>
                f.UserId == userId &&
                f.ContentType == request.ContentType &&
                f.SourceId == request.SourceId, ct);

        if (favorite is null)
        {
            favorite = new Favorite
            {
                UserId = userId,
                ContentType = request.ContentType,
                SourceId = request.SourceId,
                CreatedBy = userId
            };
            db.Favorites.Add(favorite);
        }
        else
        {
            favorite.IsDeleted = false;
            favorite.UpdatedAt = DateTime.UtcNow;
            favorite.UpdatedBy = userId;
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Concurrent add — see AddBookmarkAsync: idempotent under the unique index.
            db.Entry(favorite).State = EntityState.Detached;
            favorite = await db.Favorites.FirstOrDefaultAsync(f =>
                    f.UserId == userId &&
                    f.ContentType == request.ContentType &&
                    f.SourceId == request.SourceId, ct)
                ?? throw new InvalidOperationException("Could not save the favorite.");
        }

        return new FavoriteModel
        {
            Id = favorite.Id,
            ContentType = favorite.ContentType,
            SourceId = favorite.SourceId,
            CreatedAt = favorite.CreatedAt
        };
    }

    public async Task DeleteFavoriteAsync(string userId, string id, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var entity = await db.Favorites
            .FirstOrDefaultAsync(f => f.Id == id && f.UserId == userId && !f.IsDeleted, ct);
        if (entity is null) return;
        entity.IsDeleted = true;
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedBy = userId;
        await db.SaveChangesAsync(ct);
    }

    // ── Reading progress ──
    public async Task<IReadOnlyList<ReadingProgressModel>> GetReadingProgressAsync(string userId, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.ReadingProgress
            .Where(r => r.UserId == userId && !r.IsDeleted)
            .OrderByDescending(r => r.UpdatedAt)
            .Select(r => new ReadingProgressModel
            {
                Id = r.Id,
                SurahNumber = r.SurahNumber,
                AyahNumber = r.AyahNumber,
                JuzNumber = r.JuzNumber,
                HadithBookId = r.HadithBookId,
                HadithChapterId = r.HadithChapterId,
                HadithNumber = r.HadithNumber,
                Position = r.Position,
                IsCompleted = r.IsCompleted,
                StreakDays = r.StreakDays,
                LastCompletedAt = r.LastCompletedAt,
                UpdatedAt = r.UpdatedAt
            })
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<ReadingProgressModel> UpsertReadingProgressAsync(string userId, ReadingProgressRequest request, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        // One row per surah (Quran) or per book (Hadith): the position fields track the
        // furthest point reached, so "continue reading" has a single stable target. A
        // hadith request matches on book id; a quran request on surah number.
        var entity = await db.ReadingProgress
            .FirstOrDefaultAsync(r =>
                r.UserId == userId &&
                !r.IsDeleted &&
                (request.HadithBookId.HasValue
                    ? r.HadithBookId == request.HadithBookId
                    : r.SurahNumber == request.SurahNumber), ct);

        if (entity is null)
        {
            entity = new ReadingProgress
            {
                UserId = userId,
                SurahNumber = request.SurahNumber,
                AyahNumber = request.AyahNumber,
                JuzNumber = request.JuzNumber,
                HadithBookId = request.HadithBookId,
                HadithChapterId = request.HadithChapterId,
                HadithNumber = request.HadithNumber,
                Position = request.Position,
                IsCompleted = request.IsCompleted,
                CreatedBy = userId
            };
            db.ReadingProgress.Add(entity);
        }
        else
        {
            entity.SurahNumber = request.SurahNumber;
            entity.AyahNumber = request.AyahNumber;
            entity.JuzNumber = request.JuzNumber;
            entity.HadithBookId = request.HadithBookId;
            entity.HadithChapterId = request.HadithChapterId;
            entity.HadithNumber = request.HadithNumber;
            entity.Position = request.Position;
            // Completion is sticky — revisiting an earlier ayah/hadith must not un-complete.
            entity.IsCompleted = request.IsCompleted || entity.IsCompleted;
            entity.UpdatedAt = DateTime.UtcNow;
            entity.UpdatedBy = userId;
        }

        if (request.IsCompleted)
        {
            var now = DateTime.UtcNow;
            var today = now.Date;
            var last = entity.LastCompletedAt;

            if (last is null || last.Value.Date < today.AddDays(-1))
            {
                // First completion or a gap since the last one -> start/reset the streak.
                entity.StreakDays = 1;
                entity.LastCompletedAt = now;
            }
            else if (last.Value.Date == today.AddDays(-1))
            {
                // Consecutive day -> extend the streak.
                entity.StreakDays += 1;
                entity.LastCompletedAt = now;
            }
            // Same-day repeat: no increment, LastCompletedAt left untouched.
        }

        await db.SaveChangesAsync(ct);

        return new ReadingProgressModel
        {
            Id = entity.Id,
            SurahNumber = entity.SurahNumber,
            AyahNumber = entity.AyahNumber,
            JuzNumber = entity.JuzNumber,
            HadithBookId = entity.HadithBookId,
            HadithChapterId = entity.HadithChapterId,
            HadithNumber = entity.HadithNumber,
            Position = entity.Position,
            IsCompleted = entity.IsCompleted,
            StreakDays = entity.StreakDays,
            LastCompletedAt = entity.LastCompletedAt,
            UpdatedAt = entity.UpdatedAt
        };
    }

    // ── Feedback ──
    public async Task SubmitFeedbackAsync(string userId, FeedbackRequest request, CancellationToken ct)
    {
        // Guard the trust boundary: an out-of-range rating or a fabricated FeedbackType
        // would otherwise persist junk into the feedback table.
        if (request.Rating < 1 || request.Rating > 5)
            throw new InvalidOperationException("Rating must be between 1 and 5.");
        if (!Enum.IsDefined(request.FeedbackType))
            throw new InvalidOperationException("Invalid feedback type.");

        await using var db = await _factory.CreateDbContextAsync(ct);

        db.Feedback.Add(new Feedback
        {
            UserId = userId,
            FeedbackType = request.FeedbackType,
            ReferenceId = request.ReferenceId,
            Rating = request.Rating,
            Comment = request.Comment,
            CreatedBy = userId
        });
        await db.SaveChangesAsync(ct);
    }
}
