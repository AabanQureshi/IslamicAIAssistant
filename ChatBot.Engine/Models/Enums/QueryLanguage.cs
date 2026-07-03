using System.Text.Json.Serialization;

namespace ChatBot.Engine.Models.Enums
{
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
}
