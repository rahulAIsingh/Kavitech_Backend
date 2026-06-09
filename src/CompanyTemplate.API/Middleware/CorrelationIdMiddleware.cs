using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace CompanyTemplate.API.Middleware;

/// <summary>
/// Correlation ID Middleware per Rule 06.
/// Automatically resolves or generates a correlation ID for tracing requests across logs.
/// </summary>
public class CorrelationIdMiddleware
{
    private readonly RequestDelegate _next;
    private const string CorrelationIdHeaderKey = "X-Correlation-Id";

    public CorrelationIdMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ILogger<CorrelationIdMiddleware> logger)
    {
        // 1. Check if correlation ID was sent in request headers, otherwise generate a fresh one
        var correlationId = context.Request.Headers[CorrelationIdHeaderKey].FirstOrDefault()
                             ?? Guid.NewGuid().ToString("N");

        // 2. Set correlation ID in HttpContext items for access within the request
        context.Items["CorrelationId"] = correlationId;

        // 3. Set correlation ID in response headers so the client can reference it
        context.Response.Headers[CorrelationIdHeaderKey] = correlationId;

        // 4. Wrap the execution in an ILogger logging scope so all logs during the request include the CorrelationId
        using (logger.BeginScope(new Dictionary<string, object> { { "CorrelationId", correlationId } }))
        {
            await _next(context);
        }
    }
}
