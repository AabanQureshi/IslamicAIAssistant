using System.Text.Json.Serialization;

namespace ChatBot.Engine.Models.Enums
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
