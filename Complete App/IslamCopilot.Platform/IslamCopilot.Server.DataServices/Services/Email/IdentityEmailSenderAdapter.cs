using IslamCopilot.Server.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace IslamCopilot.Server.DataServices.Services.Email;

/// <summary>
/// Adapts Identity's <c>IEmailSender&lt;ApplicationUser&gt;</c> to <see cref="IEmailService"/>.
/// Verification/reset flows from Identity (account pages) route through Resend hosted
/// templates. The code-based reset flow has no template and no callers — it is unsupported.
/// </summary>
public class IdentityEmailSenderAdapter : IEmailSender<ApplicationUser>
{
    private readonly IEmailService _emailService;
    private readonly IOptions<ResendOptions> _options;

    public IdentityEmailSenderAdapter(IEmailService emailService, IOptions<ResendOptions> options)
    {
        _emailService = emailService;
        _options = options;
    }

    public Task SendConfirmationLinkAsync(ApplicationUser user, string email, string confirmationLink)
        => _emailService.SendEmailVerificationAsync(email, DisplayName(user), confirmationLink, _options.Value.ExpiryMinutes);

    public Task SendPasswordResetLinkAsync(ApplicationUser user, string email, string resetLink)
        => _emailService.SendPasswordResetAsync(email, DisplayName(user), resetLink, _options.Value.ExpiryMinutes);

    public Task SendPasswordResetCodeAsync(ApplicationUser user, string email, string resetCode)
        => throw new NotSupportedException(
            "Code-based password reset has no Resend template and no callers. Use the link-based flow (SendPasswordResetLinkAsync).");

    /// <summary>ApplicationUser has no display-name column; greet by the email prefix.</summary>
    private static string DisplayName(ApplicationUser user)
        => user.Email?.Split('@')[0] ?? "there";
}
