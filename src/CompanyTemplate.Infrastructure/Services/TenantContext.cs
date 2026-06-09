using CompanyTemplate.Core.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace CompanyTemplate.Infrastructure.Services;

/// <summary>
/// Tenant context implementation. Resolves TenantId dynamically from HttpContext items
/// populated by the TenantResolutionMiddleware, or falls back to standard settings.
/// </summary>
public class TenantContext : ITenantContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly Guid _defaultTenantId;

    public Guid TenantId
    {
        get
        {
            var context = _httpContextAccessor.HttpContext;
            if (context != null && context.Items.TryGetValue("TenantId", out var item) && item is Guid tenantId)
            {
                return tenantId;
            }
            return _defaultTenantId;
        }
    }

    public TenantContext(IHttpContextAccessor httpContextAccessor, IConfiguration configuration)
    {
        _httpContextAccessor = httpContextAccessor;

        var tenantIdString = configuration["TenantSettings:DefaultTenantId"];
        if (Guid.TryParse(tenantIdString, out var tenantId))
        {
            _defaultTenantId = tenantId;
        }
        else
        {
            _defaultTenantId = Guid.Parse("d0e74b78-8cb6-419b-a2c6-d984cfb77f98");
        }
    }
}
