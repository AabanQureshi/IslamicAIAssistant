using System.Text.Json.Serialization;

namespace IslamCopilot.AI.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum QueryIntent
{
    Conversation,
    Metadata,
    Reference,
    Semantic,
    Hybrid
}
