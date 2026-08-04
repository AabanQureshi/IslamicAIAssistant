using IslamCopilot.Server.DataServices.Services.Email;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace IslamCopilot.Tests.Services;

public class EmailTemplateServiceTests
{
    private static readonly IConfiguration Config = new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["App:BaseUrl"] = "https://test.example.com"
        })
        .Build();

    private readonly EmailTemplateService _sut = new(Config);

    [Fact]
    public void BuildVerification_ContainsConfirmationLink()
    {
        var (subject, html) = _sut.BuildVerification("https://example.com/verify?token=abc");
        Assert.Contains("Confirm your IslamCopilot email", subject);
        Assert.Contains("href=\"https://example.com/verify?token=abc\"", html);
        Assert.Contains("IslamCopilot", html);
    }

    [Fact]
    public void BuildVerification_IncludedBaseUrlInFooter()
    {
        var (_, html) = _sut.BuildVerification("https://example.com/verify");
        Assert.Contains("https://test.example.com", html);
    }

    [Fact]
    public void BuildResetPassword_ContainsResetLink()
    {
        var (subject, html) = _sut.BuildResetPassword("https://example.com/reset?token=xyz");
        Assert.Contains("Reset your IslamCopilot password", subject);
        Assert.Contains("href=\"https://example.com/reset?token=xyz\"", html);
    }

    [Fact]
    public void BuildTwoFactor_ContainsCode()
    {
        var (subject, html) = _sut.BuildTwoFactor("482913");
        Assert.Contains("Your IslamCopilot verification code", subject);
        Assert.Contains("482913", html);
    }

    [Fact]
    public void Constructor_DefaultsToLocalhost_WhenBaseUrlNotConfigured()
    {
        var emptyConfig = new ConfigurationBuilder().Build();
        var service = new EmailTemplateService(emptyConfig);
        var (_, html) = service.BuildVerification("https://example.com/verify");
        Assert.Contains("https://localhost:7202", html);
    }
}