using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace ChatBot.Engine.Models.Enums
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
