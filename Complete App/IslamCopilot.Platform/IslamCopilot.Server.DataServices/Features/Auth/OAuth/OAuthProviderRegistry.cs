namespace IslamCopilot.Server.DataServices.Features.Auth.OAuth;

/// <summary>
/// Resolves an external provider by name. New providers are registered here (additive).
/// </summary>
public class OAuthProviderRegistry
{
    private readonly IReadOnlyDictionary<string, IOAuthProvider> _providers;

    public OAuthProviderRegistry(IEnumerable<IOAuthProvider> providers)
    {
        _providers = providers.ToDictionary(p => p.ProviderName, StringComparer.OrdinalIgnoreCase);
    }

    public IOAuthProvider Get(string providerName)
        => _providers.TryGetValue(providerName, out var provider)
            ? provider
            : throw new InvalidOperationException($"OAuth provider '{providerName}' is not configured.");
}
