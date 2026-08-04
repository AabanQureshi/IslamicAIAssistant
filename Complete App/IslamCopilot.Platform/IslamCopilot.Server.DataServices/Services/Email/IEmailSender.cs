namespace IslamCopilot.Server.DataServices.Services.Email;

/// <summary>
/// Outbound email transport. The concrete implementation (SMTP / provider) is swappable;
/// currently a logging sender is registered until a real transport is wired.
/// </summary>
public interface IEmailSender
{
    Task SendAsync(string to, string subject, string html, CancellationToken cancellationToken = default);
}
