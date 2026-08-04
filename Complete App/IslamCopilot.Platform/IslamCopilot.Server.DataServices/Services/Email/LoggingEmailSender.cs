using Microsoft.Extensions.Logging;

namespace IslamCopilot.Server.DataServices.Services.Email;

/// <summary>
/// Placeholder transport — logs the rendered email instead of sending it.
/// Swap for a real SMTP/provider sender when credentials are available.
/// </summary>
public class LoggingEmailSender : IEmailSender
{
    private readonly ILogger<LoggingEmailSender> _logger;

    public LoggingEmailSender(ILogger<LoggingEmailSender> logger)
    {
        _logger = logger;
    }

    public Task SendAsync(string to, string subject, string html, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("EMAIL (not sent — logging transport) to {To} | subject: {Subject} | body: {Html}",
            to, subject, html);
        return Task.CompletedTask;
    }
}
