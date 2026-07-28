using IslamCopilot.Server.Data;

namespace IslamCopilot.ServiceContracts.Features.Engagement
{
    /// <summary>
    /// Service contract for submitting and retrieving user feedback.
    /// </summary>
    public interface IFeedbackService
    {
        Task<string> SubmitFeedbackAsync(Feedback feedback);
        Task<List<Feedback>> GetFeedbackAsync(string userId);
    }
}
