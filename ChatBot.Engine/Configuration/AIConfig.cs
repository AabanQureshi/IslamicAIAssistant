using System;
using System.Collections.Generic;
using System.Text;

namespace ChatBot.Engine.Configuration
{
    public class AIConfig
    {
        public string ApiKey { get; init; } = string.Empty;
        public string BaseUrl { get; init; } = string.Empty;
        public string EmbeddingModel { get; init; } = string.Empty;
        public string ChatModel { get; init; } = string.Empty;
        public string RerankModel { get; init; } = string.Empty;
        public string AgentModel { get; init; } = string.Empty;
        public string QUEModel { get; init; } = string.Empty;
    }
}
