using System.Text;

namespace IslamCopilot.AI.Models.DTOs;

public class EmbeddingRetrievalContent : IKnowledgeContent
{
    public long SourceId { get; init; }

    public string Content { get; init; } = string.Empty;
    public string? Translation { get; set; }

    /// <summary>Reranker relevance score (logit). Set by the reranking service.</summary>
    public double Score { get; set; }

    public string BuildContext()
    {
        var sb = new StringBuilder();

        sb.AppendLine("========================================");
        sb.AppendLine("Source: Semantic Retrieval");
        sb.AppendLine();
        sb.AppendLine("Content:");
        sb.AppendLine(Content);

        if (!string.IsNullOrWhiteSpace(Translation))
        {
            sb.AppendLine();
            sb.AppendLine("Translation:");
            sb.AppendLine(Translation);
        }

        sb.AppendLine();
        sb.AppendLine("========================================");

        return sb.ToString();
    }
}
