using IslamCopilot.Core.Configuration;
using OpenAI;
using System.ClientModel;

namespace IslamCopilot.Core.ChatClients
{
    public abstract class AIClient
    {
        protected OpenAIClient openAIClient;
        protected AIClient(AIConfig configuration)
        {
            openAIClient = new OpenAIClient(
                new ApiKeyCredential(configuration.ApiKey),
                new OpenAIClientOptions
                {
                    Endpoint = new Uri(configuration.BaseUrl),
                    NetworkTimeout = TimeSpan.FromSeconds(300)
                });
        }


    }
}
