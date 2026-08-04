using IslamCopilot.Server.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IslamCopilot.Server.DataServices.Features.Auth;

/// <summary>
/// Email two-factor token provider: 6-digit code, 10-minute lifetime, generated via
/// the standard data-protection token store. Registered as provider "Email2FA".
/// </summary>
public class EmailTwoFactorTokenProvider : DataProtectorTokenProvider<ApplicationUser>
{
    public EmailTwoFactorTokenProvider(
        IDataProtectionProvider dataProtectionProvider,
        IOptions<EmailTwoFactorTokenProviderOptions> options,
        ILogger<EmailTwoFactorTokenProvider> logger)
        : base(dataProtectionProvider, options, logger)
    {
    }
}

public class EmailTwoFactorTokenProviderOptions : DataProtectionTokenProviderOptions
{
    public EmailTwoFactorTokenProviderOptions()
    {
        Name = "Email2FA";
        TokenLifespan = TimeSpan.FromMinutes(10);
    }
}
