using System.Text.Json.Serialization;

namespace IslamCopilot.AI.Models.Enums;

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
