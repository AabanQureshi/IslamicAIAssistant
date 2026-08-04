using IslamCopilot.AI.Models;

namespace IslamCopilot.AI.ChatClients;

public interface IQueryUnderstandingEngine
{
    Task<QueryUnderstandingResult> UnderstandQueryAsync(string userQuery, CancellationToken cancellationToken);
}
