using System.Text.Json.Serialization;

namespace IslamCopilot.Core.Models.Enums
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RetrievalStrategy
    {
        None,
        Metadata,
        Reference,
        Semantic,
        Hybrid
    }
}
