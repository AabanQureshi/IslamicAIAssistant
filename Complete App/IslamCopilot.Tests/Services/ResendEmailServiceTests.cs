using IslamCopilot.Server.DataServices.Services.Email;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Resend;
using Xunit;

namespace IslamCopilot.Tests.Services;

public class ResendEmailServiceTests
{
    private static ResendOptions ConfiguredOptions => new()
    {
        ApiKey = "re_test_key",
        FromEmail = "sender@islamcopilot.test",
        FromName = "IslamCopilot Team",
        ExpiryMinutes = 45,
        Templates = new ResendTemplateOptions
        {
            EmailVerification = "tpl-email-verification",
            PasswordReset = "tpl-password-reset",
            Welcome = "tpl-welcome"
        }
    };

    private static (ResendEmailService Service, Mock<IResend> Resend) Build(
        ResendOptions options, ILogger<ResendEmailService>? logger = null)
    {
        var resend = new Mock<IResend>();
        resend.Setup(r => r.EmailSendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ResendResponse<Guid>(Guid.NewGuid(), null));
        var service = new ResendEmailService(resend.Object, Options.Create(options), logger ?? NullLogger<ResendEmailService>.Instance);
        return (service, resend);
    }

    [Fact]
    public async Task SendEmailVerificationAsync_UsesVerificationTemplateWithExactVariables()
    {
        var (service, resend) = Build(ConfiguredOptions);
        EmailMessage? sent = null;
        resend.Setup(r => r.EmailSendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()))
            .Callback<EmailMessage, CancellationToken>((m, _) => sent = m)
            .ReturnsAsync(new ResendResponse<Guid>(Guid.NewGuid(), null));

        await service.SendEmailVerificationAsync(
            "user@example.com", "user", "https://app.test/api/auth/confirm?token=abc", 45);

        Assert.NotNull(sent);
        Assert.Equal("tpl-email-verification", sent!.Template!.TemplateId);
        Assert.Equal("user@example.com", sent.To[0].Email);
        Assert.Equal("sender@islamcopilot.test", sent.From!.Email);
        Assert.Equal("IslamCopilot Team", sent.From.DisplayName);
        Assert.Null(sent.HtmlBody); // no HTML built in C# — the hosted template renders it
        Assert.Equal("user", sent.Template.Variables!["user_name"]);
        Assert.Equal("https://app.test/api/auth/confirm?token=abc", sent.Template.Variables["verification_url"]);
        Assert.Equal(45, sent.Template.Variables["expiry_minutes"]);
    }

    [Fact]
    public async Task SendPasswordResetAsync_UsesResetTemplateWithExactVariables()
    {
        var (service, resend) = Build(ConfiguredOptions);
        EmailMessage? sent = null;
        resend.Setup(r => r.EmailSendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()))
            .Callback<EmailMessage, CancellationToken>((m, _) => sent = m)
            .ReturnsAsync(new ResendResponse<Guid>(Guid.NewGuid(), null));

        await service.SendPasswordResetAsync(
            "user@example.com", "user", "https://app.test/Account/ResetPassword?token=xyz", 30);

        Assert.NotNull(sent);
        Assert.Equal("tpl-password-reset", sent!.Template!.TemplateId);
        Assert.Equal("user@example.com", sent.To[0].Email);
        Assert.Equal("https://app.test/Account/ResetPassword?token=xyz", sent.Template.Variables!["reset_url"]);
        Assert.Equal(30, sent.Template.Variables["expiry_minutes"]);
        Assert.Equal("user", sent.Template.Variables["user_name"]);
    }

    [Fact]
    public async Task SendWelcomeAsync_UsesWelcomeTemplateWithExactVariables()
    {
        var (service, resend) = Build(ConfiguredOptions);
        EmailMessage? sent = null;
        resend.Setup(r => r.EmailSendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()))
            .Callback<EmailMessage, CancellationToken>((m, _) => sent = m)
            .ReturnsAsync(new ResendResponse<Guid>(Guid.NewGuid(), null));

        await service.SendWelcomeAsync("user@example.com", "user", "https://app.test");

        Assert.NotNull(sent);
        Assert.Equal("tpl-welcome", sent!.Template!.TemplateId);
        Assert.Equal("user@example.com", sent.To[0].Email);
        Assert.Equal("https://app.test", sent.Template.Variables!["app_url"]);
        Assert.Equal("user", sent.Template.Variables["user_name"]);
    }

    [Fact]
    public async Task NotConfigured_DoesNotSend()
    {
        var (service, resend) = Build(new ResendOptions()); // all settings empty

        await service.SendEmailVerificationAsync("user@example.com", "user", "https://app.test/verify", 60);

        resend.Verify(r => r.EmailSendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DeliveryError_Propagates()
    {
        var resend = new Mock<IResend>();
        resend.Setup(r => r.EmailSendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Resend API unavailable"));
        var service = new ResendEmailService(resend.Object, Options.Create(ConfiguredOptions), NullLogger<ResendEmailService>.Instance);

        await Assert.ThrowsAsync<HttpRequestException>(
            () => service.SendWelcomeAsync("user@example.com", "user", "https://app.test"));
    }

    [Fact]
    public async Task NotConfigured_WarningLogsMissingSettings_NotTheUrl()
    {
        var logger = new RecordingLogger();
        var (service, _) = Build(new ResendOptions(), logger);

        await service.SendEmailVerificationAsync("user@example.com", "user", "https://app.test/verify?token=SUPERSECRET", 60);

        Assert.Contains(logger.Lines, l => l.Contains("missing", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(logger.Lines, l => l.Contains("SUPERSECRET", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Send_SuccessLogIncludesRecipientAndKind_NotTheUrl()
    {
        var logger = new RecordingLogger();
        var (service, _) = Build(ConfiguredOptions, logger);

        await service.SendEmailVerificationAsync("user@example.com", "user", "https://app.test/verify?token=SUPERSECRET", 60);

        Assert.Contains(logger.Lines, l => l.Contains("verification", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(logger.Lines, l => l.Contains("SUPERSECRET", StringComparison.OrdinalIgnoreCase));
    }

    private sealed class RecordingLogger : ILogger<ResendEmailService>
    {
        public List<string> Lines { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Lines.Add(formatter(state, exception));
    }
}
