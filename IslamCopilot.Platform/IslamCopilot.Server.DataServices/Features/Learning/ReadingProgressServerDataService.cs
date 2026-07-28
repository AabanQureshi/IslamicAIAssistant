using Microsoft.EntityFrameworkCore;
using IslamCopilot.Server.Data;
using IslamCopilot.ServiceContracts.Features.Learning;

namespace IslamCopilot.Server.DataServices.Features.Learning
{
    internal class ReadingProgressServerDataService : IReadingProgressService
    {
        private readonly AppDbContext context;

        public ReadingProgressServerDataService(AppDbContext context)
        {
            this.context = context;
        }

        public async Task<ReadingProgress?> GetProgressAsync(string userId)
        {
            return await context.ReadingProgresses
                .Where(r => r.UserId == userId && !r.IsDeleted)
                .OrderByDescending(r => r.LastReadAt)
                .FirstOrDefaultAsync();
        }

        public async Task<string> UpdateProgressAsync(string userId, ReadingProgress progress)
        {
            var existing = await context.ReadingProgresses
                .FirstOrDefaultAsync(r => r.UserId == userId && !r.IsDeleted);

            if (existing != null)
            {
                existing.SurahId = progress.SurahId;
                existing.AyahNumber = progress.AyahNumber;
                existing.HadithId = progress.HadithId;
                existing.LastPosition = progress.LastPosition;
                existing.PercentComplete = progress.PercentComplete;
                existing.LastReadAt = DateTime.UtcNow;
                existing.UpdatedAt = DateTime.UtcNow;
                existing.UpdatedBy = userId;
                await context.SaveChangesAsync();
                return existing.Id;
            }
            else
            {
                progress.UserId = userId;
                progress.LastReadAt = DateTime.UtcNow;
                context.ReadingProgresses.Add(progress);
                await context.SaveChangesAsync();
                return progress.Id;
            }
        }
    }
}
