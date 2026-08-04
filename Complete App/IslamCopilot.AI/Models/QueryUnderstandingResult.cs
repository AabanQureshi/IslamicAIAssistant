using IslamCopilot.AI.Models.Enums;

namespace IslamCopilot.AI.Models;

public class QueryUnderstandingResult
{
    public QueryIntent Intent { get; set; }

    public QueryOperation Operation { get; set; }

    public QueryLanguage Language { get; set; }

    public RetrievalInfo Retrieval { get; set; } = new();

    public QueryEntities Entities { get; set; } = new();
}
