using CompanyTemplate.Core.Entities.Config;
using CompanyTemplate.Core.Interfaces;
using CompanyTemplate.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace CompanyTemplate.API.Middleware;

/// <summary>
/// Pre-authentication tenant resolution middleware.
/// Implements the bootstrap tenant sequence outlined in Rule 03.
/// Resolves tenant context based on request Host name if multi-tenancy is enabled.
/// </summary>
public class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly Guid _defaultTenantId;
    private readonly bool _multiTenancyEnabled;

    public TenantResolutionMiddleware(RequestDelegate next, IConfiguration configuration)
    {
        _next = next;
        
        _multiTenancyEnabled = configuration.GetValue<bool>("TenantSettings:MultiTenancyEnabled");
        
        var defaultTenantStr = configuration["TenantSettings:DefaultTenantId"];
        if (!Guid.TryParse(defaultTenantStr, out _defaultTenantId))
        {
            _defaultTenantId = Guid.Parse("d0e74b78-8cb6-419b-a2c6-d984cfb77f98");
        }
    }

    public async Task InvokeAsync(HttpContext context, AppDbContext dbContext)
    {
        Guid tenantId = _defaultTenantId;

        if (_multiTenancyEnabled)
        {
            // 1. Extract hostname from HttpContext (Rule 03)
            var host = context.Request.Host.Host;

            // 2. Query configurations or db matching the host name (e.g., config values or domains)
            // In a fully developed multi-tenant system, this queries auth.TenantDomain table.
            // For the starter template, we read from a mocked list or config value for simplicity,
            // or perform a configuration lookup.
            var tenantDomain = await dbContext.ConfigValues
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Key == "TENANT_DOMAIN" && c.Value == host && c.IsActive);

            if (tenantDomain == null)
            {
                // 3. Not found → return 404 (do NOT reveal details for security / Rule 03)
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            tenantId = tenantDomain.TenantId;
        }

        // 4. Set HttpContext.Items["TenantId"] for consumption by scoped services (TenantContext)
        context.Items["TenantId"] = tenantId;

        await _next(context);
    }
}
