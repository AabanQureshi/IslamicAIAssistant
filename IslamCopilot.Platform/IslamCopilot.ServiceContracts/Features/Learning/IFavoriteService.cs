using IslamCopilot.Server.Data;

namespace IslamCopilot.ServiceContracts.Features.Learning
{
    /// <summary>
    /// Service contract for managing user favorites.
    /// </summary>
    public interface IFavoriteService
    {
        Task<List<Favorite>> GetFavoritesAsync(string userId);
        Task<string> AddFavoriteAsync(Favorite favorite);
        Task<int> RemoveFavoriteAsync(string id);
    }
}
