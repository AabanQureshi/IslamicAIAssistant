using Microsoft.EntityFrameworkCore;
using IslamCopilot.Server.Data;
using IslamCopilot.ServiceContracts.Features.Learning;

namespace IslamCopilot.Server.DataServices.Features.Learning
{
    internal class BookmarkServerDataService : IBookmarkService
    {
        private readonly AppDbContext context;

        public BookmarkServerDataService(AppDbContext context)
        {
            this.context = context;
        }

        public async Task<List<Bookmark>> GetBookmarksAsync(string userId)
        {
            return await context.Bookmarks
                .Where(b => b.UserId == userId && !b.IsDeleted)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();
        }

        public async Task<string> AddBookmarkAsync(Bookmark bookmark)
        {
            context.Bookmarks.Add(bookmark);
            await context.SaveChangesAsync();
            return bookmark.Id;
        }

        public async Task<int> RemoveBookmarkAsync(string id)
        {
            var bookmark = await context.Bookmarks.FirstOrDefaultAsync(b => b.Id == id);
            if (bookmark == null)
                return 0;

            bookmark.IsDeleted = true;
            bookmark.UpdatedAt = DateTime.UtcNow;
            return await context.SaveChangesAsync();
        }
    }
}
