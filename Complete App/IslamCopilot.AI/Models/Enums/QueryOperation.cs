using System.Text.Json.Serialization;

namespace IslamCopilot.AI.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum QueryOperation
{
    // General
    None = 0,
    Greeting,

    // Quran
    ExplainAyah,
    ExplainSurah,
    SearchQuran,
    TranslationLookup,
    TafsirLookup,
    MetadataLookup,

    // Hadith
    ExplainHadith,
    SearchHadith
}
