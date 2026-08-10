using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Resend;

namespace IslamCopilot.Server.DataServices.Services.Email;

/// <summary>
/// Sends transactional email through the Resend API using hosted dashboard templates.
/// No HTML is built in C# — the template ID and variables are passed straight through.
/// When Resend is not configured the call degrades loudly (warn + skip), mirroring
/// <see cref="SmtpEmailSender"/>. Delivery failures propagate: the SDK throws on non-2xx.
/// Log lines carry recipient and kind only — never keys, tokens, or URLs.
/// </summary>
public class ResendEmailService : IEmailService
{
    private readonly IResend _resend;
    private readonly IOptions<ResendOptions> _options;
    private readonly ILogger<ResendEmailService> _logger;

    public ResendEmailService(IResend resend, IOptions<ResendOptions> options, ILogger<ResendEmailService> logger)
    {
        _resend = resend;
        _options = options;
        _logger = logger;
    }

    public Task SendEmailVerificationAsync(string email, string userName, string verificationUrl, int expiryMinutes, CancellationToken cancellationToken = default)
        => SendAsync(email, "verification", _options.Value.Templates.EmailVerification, new Dictionary<string, object>
        {
            ["user_name"] = userName,
            ["verification_url"] = verificationUrl,
            ["expiry_minutes"] = expiryMinutes
        }, cancellationToken);

    public Task SendPasswordResetAsync(string email, string userName, string resetUrl, int expiryMinutes, CancellationToken cancellationToken = default)
        => SendAsync(email, "password reset", _options.Value.Templates.PasswordReset, new Dictionary<string, object>
        {
            ["user_name"] = userName,
            ["reset_url"] = resetUrl,
            ["expiry_minutes"] = expiryMinutes
        }, cancellationToken);

    public Task SendWelcomeAsync(string email, string userName, string appUrl, CancellationToken cancellationToken = default)
        => SendAsync(email, "welcome", _options.Value.Templates.Welcome, new Dictionary<string, object>
        {
            ["user_name"] = userName,
            ["app_url"] = appUrl
        }, cancellationToken);

    private async Task SendAsync(string email, string kind, string templateId, Dictionary<string, object> variables, CancellationToken cancellationToken)
    {
        var options = _options.Value;
        if (!options.IsConfigured)
        {
            _logger.LogWarning(
                "Resend not configured (missing {Missing}) — {Kind} email to {Email} was not sent.",
                string.Join(", ", options.MissingSettings), kind, email);
            return;
        }

        var message = new EmailMessage
        {
            From = new EmailAddress { Email = options.FromEmail, DisplayName = options.FromName },
            To = email,
            Subject = null, // the hosted template supplies the subject
            Template = new EmailMessageTemplate { TemplateId = templateId, Variables = variables }
        };

        await _resend.EmailSendAsync(message, cancellationToken);
        _logger.LogInformation("Resend {Kind} email sent to {Email}.", kind, email);
    }
}
