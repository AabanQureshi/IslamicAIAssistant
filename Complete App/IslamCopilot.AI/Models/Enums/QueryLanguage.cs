using System.Text.Json.Serialization;

namespace IslamCopilot.AI.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum QueryLanguage
{
    Unknown,
    Arabic,
    English,
    Urdu,
    RomanUrdu,
    Mixed
}
