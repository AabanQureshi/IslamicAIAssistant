using Microsoft.EntityFrameworkCore;
using IslamCopilot.Server.Data;
using IslamCopilot.ServiceContracts.Features.Learning;

namespace IslamCopilot.Server.DataServices.Features.Learning
{
    internal class FavoriteServerDataService : IFavoriteService
    {
        private readonly AppDbContext context;

        public FavoriteServerDataService(AppDbContext context)
        {
            this.context = context;
        }

        public async Task<List<Favorite>> GetFavoritesAsync(string userId)
        {
            return await context.Favorites
                .Where(f => f.UserId == userId)
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync();
        }

        public async Task<string> AddFavoriteAsync(Favorite favorite)
        {
            context.Favorites.Add(favorite);
            await context.SaveChangesAsync();
            return favorite.Id;
        }

        public async Task<int> RemoveFavoriteAsync(string id)
        {
            return await context.Favorites
                .Where(f => f.Id == id)
                .ExecuteDeleteAsync();
        }
    }
}
