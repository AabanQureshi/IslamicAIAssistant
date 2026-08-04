using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace IslamCopilot.Server.DataServices.Services;

/// <summary>
/// Records every authenticated API request to the audit log.
/// </summary>
public class AuditMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AuditMiddleware> _logger;

    public AuditMiddleware(RequestDelegate next, ILogger<AuditMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, AuditService audit)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            audit.Write(
                userId ?? "unknown",
                "api-request",
                context.Request.RouteValues["controller"]?.ToString() ?? context.Request.Path,
                entityId: context.Request.RouteValues["id"]?.ToString(),
                details: new { method = context.Request.Method, path = context.Request.Path.ToString() });
        }

        await _next(context);
    }
}
