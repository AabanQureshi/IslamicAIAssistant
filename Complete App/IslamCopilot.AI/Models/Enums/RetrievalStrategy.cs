using System.Text.Json.Serialization;

namespace IslamCopilot.AI.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum RetrievalStrategy
{
    None,
    Metadata,
    Reference,
    Semantic,
    Hybrid
}
