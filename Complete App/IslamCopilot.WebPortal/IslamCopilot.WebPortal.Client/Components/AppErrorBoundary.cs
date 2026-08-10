using IslamCopilot.Framework.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace IslamCopilot.WebPortal.Client.Components;

/// <summary>
/// Circuit-wide error boundary replacing Blazor's default #blazor-error-ui popup.
/// Unhandled exceptions render a minimal inline fallback and surface the detail through
/// the app's toaster: the full exception in Development, a safe message otherwise.
/// </summary>
public sealed class AppErrorBoundary : ErrorBoundary
{
    [Inject] private ToastService Toast { get; set; } = default!;

    public AppErrorBoundary()
    {
        // ErrorContent is a settable parameter, not overridable — assign the minimal
        // fallback in the constructor so the boundary never renders the stock Blazor UI.
        ErrorContent = DefaultErrorContent;
    }

    protected override Task OnErrorAsync(Exception exception)
    {
        var isDev = string.Equals(
            Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"),
            "Development",
            StringComparison.OrdinalIgnoreCase);

        // In Development the complete stack supports debugging; in production only the
        // exception message reaches the toaster — never expose internals to end users.
        Toast.ShowError(isDev ? exception.ToString() : "Something went wrong. " + exception.Message);
        return Task.CompletedTask;
    }

    private static readonly RenderFragment<Exception> DefaultErrorContent = _ => builder =>
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "text-sm text-charcoal-mid");
        builder.AddContent(2, "Something went wrong. Use the navigation to continue.");
        builder.CloseElement();
    };
}
