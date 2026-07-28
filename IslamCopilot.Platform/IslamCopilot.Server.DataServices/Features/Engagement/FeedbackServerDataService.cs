using Microsoft.EntityFrameworkCore;
using IslamCopilot.Server.Data;
using IslamCopilot.ServiceContracts.Features.Engagement;

namespace IslamCopilot.Server.DataServices.Features.Engagement
{
    internal class FeedbackServerDataService : IFeedbackService
    {
        private readonly AppDbContext context;

        public FeedbackServerDataService(AppDbContext context)
        {
            this.context = context;
        }

        public async Task<string> SubmitFeedbackAsync(Feedback feedback)
        {
            context.Feedbacks.Add(feedback);
            await context.SaveChangesAsync();
            return feedback.Id;
        }

        public async Task<List<Feedback>> GetFeedbackAsync(string userId)
        {
            return await context.Feedbacks
                .Where(f => f.UserId == userId)
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync();
        }
    }
}
