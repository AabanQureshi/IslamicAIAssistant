using IslamCopilot.AI.Configuration;
using OpenAI;
using System.ClientModel;

namespace IslamCopilot.AI.ChatClients;

/// <summary>
/// Shared OpenAI-compatible client factory. Each derived service builds its
/// own typed client from the same <see cref="AIConfig"/>.
/// </summary>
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
