using IslamCopilot.Server.DataServices.Features.Auth.OAuth;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace IslamCopilot.Tests.Auth;

public class GoogleOAuthProviderTests
{
    [Fact]
    public void Constructor_EmptyConfig_ThrowsInvalidOperationException()
    {
        var emptyConfig = new ConfigurationBuilder().Build();
        var ex = Assert.Throws<InvalidOperationException>(() => new GoogleOAuthProvider(emptyConfig));
        Assert.Contains("ClientId", ex.Message);
    }

    [Fact]
    public void Constructor_ValidConfig_DoesNotThrow()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Authentication:Google:ClientId"] = "test-client-id"
            })
            .Build();

        var provider = new GoogleOAuthProvider(config);
        Assert.Equal("Google", provider.ProviderName);
    }
}