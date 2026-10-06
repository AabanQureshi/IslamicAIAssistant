using System.Runtime.CompilerServices;
using System.Security.Claims;
using System.Text;
using IslamCopilot.Server.DataServices.Controllers.AI;
using IslamCopilot.ServiceContracts.Features.AI.Chat;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace IslamCopilot.Tests.Chat;

public sealed class AiChatControllerTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Stream_ProviderFailure_EmitsGenericErrorAfterOptionalTokens(bool emitToken)
    {
        var service = new Mock<IAiChatDataService>();
        service.Setup(s => s.StreamChatAsync(It.IsAny<AiChatRequest>(), "user", It.IsAny<CancellationToken>()))
            .Returns((AiChatRequest _, string _, CancellationToken ct) => FailAsync(emitToken, ct));
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "user")], "test")),
            TraceIdentifier = "test-request"
        };
        context.Response.Body = new MemoryStream();
        var controller = new AiChatController(service.Object, NullLogger<AiChatController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = context }
        };

        await controller.Stream(new AiChatRequest { Message = "Ramadan" });

        var body = Encoding.UTF8.GetString(((MemoryStream)context.Response.Body).ToArray());
        Assert.Contains("event: error", body);
        Assert.Contains("test-request", body);
        Assert.DoesNotContain("private-provider-detail", body);
        Assert.Equal(emitToken, body.Contains("event: token", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Stream_MissingUserId_RejectsBeforeCallingService()
    {
        var service = new Mock<IAiChatDataService>(MockBehavior.Strict);
        var context = new DefaultHttpContext();
        var controller = new AiChatController(service.Object, NullLogger<AiChatController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = context }
        };

        await controller.Stream(new AiChatRequest { Message = "Ramadan" });

        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
        service.VerifyNoOtherCalls();
    }

    private static async IAsyncEnumerable<AiChatEvent> FailAsync(
        bool emitToken, [EnumeratorCancellation] CancellationToken ct)
    {
        await Task.Yield();
        ct.ThrowIfCancellationRequested();
        if (emitToken)
            yield return new AiChatTokenEvent("Partial answer");
        throw new InvalidOperationException("private-provider-detail");
    }
}
