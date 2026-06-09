using System.ComponentModel;
using CompanyTemplate.Core.Interfaces;
using CompanyTemplate.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace CompanyTemplate.Infrastructure.Services;

/// <summary>
/// Resolves configuration values from cfg.ConfigValue.
/// Uses a memory cache (5-minute TTL) to prevent performance issues.
/// </summary>
public class ConfigResolver : IConfigResolver
{
    private readonly AppDbContext _context;
    private readonly IMemoryCache _cache;
    private readonly ITenantContext _tenantContext;

    public ConfigResolver(AppDbContext context, IMemoryCache cache, ITenantContext tenantContext)
    {
        _context = context;
        _cache = cache;
        _tenantContext = tenantContext;
    }

    public async Task<T?> GetAsync<T>(string key, Guid? tenantId = null)
    {
        var stringValue = await GetStringAsync(key, tenantId);
        if (stringValue == null) return default;

        try
        {
            var converter = TypeDescriptor.GetConverter(typeof(T));
            return (T?)converter.ConvertFromString(stringValue);
        }
        catch
        {
            return default;
        }
    }

    public async Task<string?> GetStringAsync(string key, Guid? tenantId = null)
    {
        var resolvedTenantId = tenantId ?? _tenantContext.TenantId;
        var cacheKey = $"Config_{resolvedTenantId}_{key}";

        if (!_cache.TryGetValue(cacheKey, out string? value))
        {
            // 1. Look up tenant-specific config
            var config = await _context.ConfigValues
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.TenantId == resolvedTenantId && c.Key == key && c.IsActive);

            if (config != null)
            {
                value = config.Value;
            }
            else
            {
                // 2. Fallback to GLOBAL scope configuration (where TenantId is empty Guid)
                var globalConfig = await _context.ConfigValues
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.TenantId == Guid.Empty && c.Key == key && c.IsActive);

                value = globalConfig?.Value;
            }

            // Cache config value (5 minute TTL)
            var cacheOptions = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
            };
            _cache.Set(cacheKey, value, cacheOptions);
        }

        return value;
    }
}
