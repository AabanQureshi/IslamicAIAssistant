
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Net;

public class ErrorHandlerMiddleware
{
    private readonly RequestDelegate _next;

    private readonly ILogger<ErrorHandlerMiddleware> _logger;
    public ErrorHandlerMiddleware(RequestDelegate next, ILogger<ErrorHandlerMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }
    public async Task Invoke(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception exception)
        {
            string errorId = Guid.NewGuid().ToString().ToLower();
            var response = context.Response;
            response.ContentType = "application/json";
            response.StatusCode = (int)HttpStatusCode.InternalServerError;

            _logger.LogError(exception, "Unhandled exception (errorId: {ErrorId})", errorId);
            await response.WriteAsync(
                $"{{\"error\":\"An unexpected error occurred. Please try again later.\",\"errorId\":\"{errorId}\"}}");
        }
    }
}