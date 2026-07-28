using IslamCopilot.Server.Data;

namespace IslamCopilot.ServiceContracts.Features.Learning
{
    /// <summary>
    /// Service contract for tracking and updating user reading progress.
    /// </summary>
    public interface IReadingProgressService
    {
        Task<ReadingProgress?> GetProgressAsync(string userId);
        Task<string> UpdateProgressAsync(string userId, ReadingProgress progress);
    }
}
