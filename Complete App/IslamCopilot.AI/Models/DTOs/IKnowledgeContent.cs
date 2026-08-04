namespace IslamCopilot.AI.Models.DTOs;

public interface IKnowledgeContent
{
    public string BuildContext();
}

public class RetrievalResult
{
    public IEnumerable<IKnowledgeContent> Contents { get; init; } = [];

    public Dictionary<string, object> Metadata { get; init; } = [];

    /// <summary>Estimated total matches (from the resource estimator), used by strategies
    /// to report accurate totals and partial-coverage notes.</summary>
    public int? TotalCount { get; set; }
}
