using System.Text.Json.Serialization;

namespace ChatBot.Engine.Models.Enums
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum Requirement
    {
        Ayah,
        Translation,
        Tafsir,
        Hadith,
        Metadata,
        Embeddings
    }
}
