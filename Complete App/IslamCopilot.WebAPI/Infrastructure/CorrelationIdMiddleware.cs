using System.Diagnostics;

namespace IslamCopilot.WebAPI.Infrastructure;

/// <summary>
/// Emits and honors an X-Correlation-Id so audit entries and logs can be tied together
/// across the request path.
/// </summary>
public class CorrelationIdMiddleware
{
    private readonly RequestDelegate _next;

    public CorrelationIdMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers["X-Correlation-Id"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(correlationId))
            correlationId = Activity.Current?.Id ?? Guid.NewGuid().ToString("N");

        context.Response.Headers["X-Correlation-Id"] = correlationId;

        // Tag the activity so structured logs include the correlation id.
        Activity.Current?.AddTag("correlation.id", correlationId);

        await _next(context);
    }
}
