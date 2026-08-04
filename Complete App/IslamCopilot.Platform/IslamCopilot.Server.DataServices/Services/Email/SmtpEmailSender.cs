using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;

namespace IslamCopilot.Server.DataServices.Services.Email;

/// <summary>
/// SMTP transport for outbound email. Credentials come from the "Smtp" config
/// section (env var Smtp__Host / user-secrets, never committed). Message bodies
/// are never logged — only recipient and subject.
/// </summary>
public class SmtpEmailSender : IEmailSender
{
    private readonly SmtpOptions _options;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(SmtpOptions options, ILogger<SmtpEmailSender> logger)
    {
        _options = options;
        _logger = logger;
    }

    public async Task SendAsync(string to, string subject, string html, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.Host))
        {
            // Not configured — degrade loudly but safely rather than silently swallowing mail.
            _logger.LogWarning("SMTP not configured (Smtp:Host missing) — email to {To} with subject {Subject} was not sent.", to, subject);
            return;
        }

        using var client = new SmtpClient(_options.Host, _options.Port)
        {
            EnableSsl = _options.EnableSsl,
            Credentials = string.IsNullOrWhiteSpace(_options.Username)
                ? null
                : new NetworkCredential(_options.Username, _options.Password)
        };

        using var message = new MailMessage
        {
            From = new MailAddress(_options.From),
            Subject = subject,
            Body = html,
            IsBodyHtml = true
        };
        message.To.Add(to);

        await client.SendMailAsync(message, cancellationToken);
        _logger.LogInformation("Email sent to {To} | subject: {Subject}", to, subject);
    }
}

/// <summary>SMTP settings. Bound from the "Smtp" configuration section.</summary>
public class SmtpOptions
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public bool EnableSsl { get; set; } = true;
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string From { get; set; } = "noreply@islamcopilot.app";
}
