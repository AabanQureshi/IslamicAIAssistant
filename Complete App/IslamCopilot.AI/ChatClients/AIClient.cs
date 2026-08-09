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
    protected OpenAIClient? openAIClient;

    /// <summary>False when the AI provider (API key/base URL) is not configured. Derived
    /// callers should surface a friendly "AI not configured" state instead of throwing —
    /// ApiKeyCredential("") throws in the ctor, which was crashing page render at DI time.</summary>
    public bool IsConfigured { get; }

    protected AIClient(AIConfig configuration)
    {
        IsConfigured = !string.IsNullOrWhiteSpace(configuration.ApiKey)
                       && !string.IsNullOrWhiteSpace(configuration.BaseUrl);
        if (!IsConfigured)
        {
            return; // openAIClient stays null; callers check IsConfigured
        }

        openAIClient = new OpenAIClient(
            new ApiKeyCredential(configuration.ApiKey),
            new OpenAIClientOptions
            {
                Endpoint = new Uri(configuration.BaseUrl),
                NetworkTimeout = TimeSpan.FromSeconds(300)
            });
    }
}
