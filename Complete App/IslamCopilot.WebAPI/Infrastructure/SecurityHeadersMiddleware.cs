namespace IslamCopilot.WebAPI.Infrastructure;

/// <summary>
/// Adds hardened response headers. The API serves no inline content, so the CSP is
/// deliberately restrictive.
/// </summary>
public class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;

    public SecurityHeadersMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;

        if (!context.Response.Headers.ContainsKey("Strict-Transport-Security"))
            headers["Strict-Transport-Security"] = "max-age=2592000; includeSubDomains";
        if (!context.Response.Headers.ContainsKey("X-Content-Type-Options"))
            headers["X-Content-Type-Options"] = "nosniff";
        if (!context.Response.Headers.ContainsKey("X-Frame-Options"))
            headers["X-Frame-Options"] = "DENY";
        if (!context.Response.Headers.ContainsKey("Referrer-Policy"))
            headers["Referrer-Policy"] = "no-referrer";
        if (!context.Response.Headers.ContainsKey("Content-Security-Policy"))
            headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";

        await _next(context);
    }
}
