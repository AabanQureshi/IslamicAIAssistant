using IslamCopilot.Server.Data;

namespace IslamCopilot.ServiceContracts.Features.Learning
{
    /// <summary>
    /// Service contract for managing user bookmarks.
    /// </summary>
    public interface IBookmarkService
    {
        Task<List<Bookmark>> GetBookmarksAsync(string userId);
        Task<string> AddBookmarkAsync(Bookmark bookmark);
        Task<int> RemoveBookmarkAsync(string id);
    }
}
