using System.Text.Json.Serialization;

namespace IslamCopilot.Core.Models.Enums
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum QueryIntent
    {
        Conversation,
        Metadata,
        Reference,
        Semantic,
        Hybrid
    }
}
