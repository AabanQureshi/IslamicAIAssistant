namespace IslamCopilot.Server.DataServices.Features.Auth.OAuth;

/// <summary>Normalized identity returned by an external login provider.</summary>
public record ExternalUserInfo(string Provider, string ProviderKey, string Email, string Name);

/// <summary>
/// Validates an external provider's ID token and returns the normalized identity.
/// Implementations are additive (Google now, Microsoft/Apple later).
/// </summary>
public interface IOAuthProvider
{
    string ProviderName { get; }

    Task<ExternalUserInfo> ValidateIdTokenAsync(string idToken, CancellationToken cancellationToken);
}
