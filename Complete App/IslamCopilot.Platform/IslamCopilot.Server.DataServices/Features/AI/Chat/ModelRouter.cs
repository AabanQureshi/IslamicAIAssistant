using IslamCopilot.AI.Models.Enums;

namespace IslamCopilot.Server.DataServices.Features.AI.Chat;

/// <summary>
/// Routes each operation to a model tier. Cheap models for simple queries,
/// premium for complex reasoning — per the Model Selection docs.
/// </summary>
public static class ModelRouter
{
    public static string SelectTier(QueryOperation operation)
        => operation switch
        {
            QueryOperation.Greeting or QueryOperation.MetadataLookup => "cheap",
            QueryOperation.ExplainSurah or QueryOperation.SearchQuran or QueryOperation.SearchHadith => "premium",
            _ => "standard"
        };
}
