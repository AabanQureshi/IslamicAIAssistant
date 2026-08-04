using IslamCopilot.AI.Models.DTOs;

namespace IslamCopilot.AI.Builder;

public interface IContextBuilder
{
    string BuildContext(
        string originalQuery,
        string elaboratedQuery,
        RetrievalResult retrievalResult);
}
