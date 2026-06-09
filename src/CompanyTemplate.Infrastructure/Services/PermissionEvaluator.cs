using CompanyTemplate.Core.Interfaces;
using CompanyTemplate.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace CompanyTemplate.Infrastructure.Services;

/// <summary>
/// Evaluates user permissions using database RBAC tables.
/// Caches permissions in IMemoryCache with a short duration to prevent DB hammering.
/// </summary>
public class PermissionEvaluator : IPermissionEvaluator
{
    private readonly AppDbContext _context;
    private readonly IMemoryCache _cache;

    public PermissionEvaluator(AppDbContext context, IMemoryCache cache)
    {
        _context = context;
        _cache = cache;
    }

    public async Task<bool> HasPermissionAsync(int userId, string permissionKey)
    {
        // 6-layer permission check: we check if the permission key exists in the resolved user permissions list.
        var permissions = await GetUserPermissionsAsync(userId);
        return permissions.Contains(permissionKey);
    }

    public async Task<List<string>> GetUserPermissionsAsync(int userId)
    {
        var cacheKey = $"UserPermissions_{userId}";

        if (!_cache.TryGetValue(cacheKey, out List<string>? permissions) || permissions == null)
        {
            // Query user permissions by joining UserRoles -> RolePermissions -> Permissions
            permissions = await _context.UserRoles
                .AsNoTracking()
                .Where(ur => ur.UserId == userId && ur.User.IsActive && !ur.User.IsDeleted)
                .SelectMany(ur => ur.Role.RolePermissions)
                .Where(rp => rp.Role.IsActive && !rp.Role.IsDeleted && rp.Permission.IsActive)
                .Select(rp => rp.Permission.Key)
                .Distinct()
                .ToListAsync();

            // Cache permissions for 2 minutes (invalidated on user role assignment changes in production)
            var cacheOptions = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2)
            };

            _cache.Set(cacheKey, permissions, cacheOptions);
        }

        return permissions;
    }
}
