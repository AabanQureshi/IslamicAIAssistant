using Google.Apis.Auth;
using Microsoft.Extensions.Configuration;

namespace IslamCopilot.Server.DataServices.Features.Auth.OAuth;

/// <summary>
/// Validates Google ID tokens server-side. Audience must match our configured
/// Google client id — prevents tokens minted for another app being accepted.
/// </summary>
public class GoogleOAuthProvider : IOAuthProvider
{
    private readonly string _clientId;

    public string ProviderName => "Google";

    public GoogleOAuthProvider(IConfiguration config)
    {
        _clientId = config["Authentication:Google:ClientId"]
                    ?? throw new InvalidOperationException("Authentication:Google:ClientId not configured.");
    }

    public async Task<ExternalUserInfo> ValidateIdTokenAsync(string idToken, CancellationToken cancellationToken)
    {
        var payload = await GoogleJsonWebSignature.ValidateAsync(idToken, new GoogleJsonWebSignature.ValidationSettings
        {
            Audience = [_clientId]
        });

        return new ExternalUserInfo(
            Provider: ProviderName,
            ProviderKey: payload.Subject,
            Email: payload.Email ?? string.Empty,
            Name: payload.Name ?? string.Empty);
    }
}
