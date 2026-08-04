namespace IslamCopilot.ServiceContracts.Features.UserContent;

public interface IUserContentDataService
{
    // ── Bookmarks ──
    Task<IReadOnlyList<BookmarkModel>> GetBookmarksAsync(string userId, CancellationToken ct);
    Task<BookmarkModel> AddBookmarkAsync(string userId, BookmarkRequest request, CancellationToken ct);
    Task DeleteBookmarkAsync(string userId, string id, CancellationToken ct);

    // ── Favorites ──
    Task<IReadOnlyList<FavoriteModel>> GetFavoritesAsync(string userId, CancellationToken ct);
    Task<FavoriteModel> AddFavoriteAsync(string userId, FavoriteRequest request, CancellationToken ct);
    Task DeleteFavoriteAsync(string userId, string id, CancellationToken ct);

    // ── Reading progress ──
    Task<IReadOnlyList<ReadingProgressModel>> GetReadingProgressAsync(string userId, CancellationToken ct);
    Task<ReadingProgressModel> UpsertReadingProgressAsync(string userId, ReadingProgressRequest request, CancellationToken ct);

    // ── Feedback ──
    Task SubmitFeedbackAsync(string userId, FeedbackRequest request, CancellationToken ct);
}
