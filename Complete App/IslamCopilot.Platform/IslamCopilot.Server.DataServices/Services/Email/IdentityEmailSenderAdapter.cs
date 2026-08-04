using IslamCopilot.Server.Data;
using Microsoft.AspNetCore.Identity;

namespace IslamCopilot.Server.DataServices.Services.Email;

/// <summary>
/// Adapts our <see cref="IEmailSender"/> to Identity's <c>IEmailSender&lt;ApplicationUser&gt;</c>
/// so verification/reset flows from Identity route through our templated transport.
/// </summary>
public class IdentityEmailSenderAdapter : IEmailSender<ApplicationUser>
{
    private readonly IEmailSender _sender;
    private readonly EmailTemplateService _templates;

    public IdentityEmailSenderAdapter(IEmailSender sender, EmailTemplateService templates)
    {
        _sender = sender;
        _templates = templates;
    }

    public async Task SendConfirmationLinkAsync(ApplicationUser user, string email, string confirmationLink)
    {
        var (subject, html) = _templates.BuildVerification(confirmationLink);
        await _sender.SendAsync(email, subject, html);
    }

    public async Task SendPasswordResetLinkAsync(ApplicationUser user, string email, string resetLink)
    {
        var (subject, html) = _templates.BuildResetPassword(resetLink);
        await _sender.SendAsync(email, subject, html);
    }

    public async Task SendPasswordResetCodeAsync(ApplicationUser user, string email, string resetCode)
    {
        var (subject, html) = _templates.BuildResetPassword($"{resetCode}");
        await _sender.SendAsync(email, subject, html);
    }
}
