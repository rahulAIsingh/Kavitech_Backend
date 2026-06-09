using System.Text.Json;
using CompanyTemplate.Core.DTOs;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CompanyTemplate.API.Middleware;

/// <summary>
/// Catches all unhandled exceptions, logs them with the Correlation ID, and
/// returns a standardized user-safe ApiError response. Per Rule 06 and Rule 08.
/// </summary>
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger, IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var correlationId = context.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");

        // 1. Log the full details internally including correlation ID for searchability (Rule 06)
        _logger.LogError(exception, "Unhandled exception occurred during request execution. CorrelationId: {CorrelationId}", correlationId);

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;

        // 2. Format user-safe error contract. Never expose stack traces or raw SQL (Rule 99)
        var errorResponse = ApiError.Internal(correlationId);

        // In development only, we can append technical details if needed, but it's safer to keep the shape consistent
        if (_env.IsDevelopment())
        {
            errorResponse.Message = $"[DEV ONLY] {exception.Message}";
        }

        var jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        var json = JsonSerializer.Serialize(errorResponse, jsonOptions);
        await context.Response.WriteAsync(json);
    }
}
