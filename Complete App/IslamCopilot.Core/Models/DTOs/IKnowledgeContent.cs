namespace IslamCopilot.Core.Models.DTOs
{
    public interface IKnowledgeContent
    {
        public string BuildContext();
    }
    public class RetrievalResult
    {
        public IEnumerable<IKnowledgeContent> Contents { get; init; } = [];

        public Dictionary<string, object> Metadata { get; init; } = [];
    }
}
