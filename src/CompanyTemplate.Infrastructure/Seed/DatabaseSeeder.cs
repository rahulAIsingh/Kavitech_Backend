using CompanyTemplate.Core.Entities.Auth;
using CompanyTemplate.Core.Entities.Config;
using CompanyTemplate.Core.Interfaces;
using CompanyTemplate.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CompanyTemplate.Infrastructure.Seed;

/// <summary>
/// Seeds base configurations, system roles, granular permissions, and a bootstrap admin user.
/// </summary>
public static class DatabaseSeeder
{
    public static async Task SeedAsync(AppDbContext context, IPasswordHasher passwordHasher)
    {
        // Ensure database is created and migrations are applied
        await context.Database.MigrateAsync();

        var tenantId = Guid.Parse("d0e74b78-8cb6-419b-a2c6-d984cfb77f98");
        var now = DateTime.UtcNow;

        // 1. Seed Config Values (Rule 01)
        var hasConfigs = await context.ConfigValues.AnyAsync();
        if (!hasConfigs)
        {
            var configs = new List<ConfigValue>
            {
                new() { TenantId = tenantId, Key = "AUTH_MAX_FAILED_ATTEMPTS", Value = "5", Scope = "GLOBAL", Description = "Max failed login attempts before lockout", CreatedAtUtc = now, CreatedBy = "SEEDER" },
                new() { TenantId = tenantId, Key = "AUTH_LOCKOUT_MINUTES", Value = "15", Scope = "GLOBAL", Description = "Lockout duration in minutes", CreatedAtUtc = now, CreatedBy = "SEEDER" },
                new() { TenantId = tenantId, Key = "AUTH_REFRESH_TOKEN_EXPIRY_DAYS", Value = "7", Scope = "GLOBAL", Description = "Refresh token validity in days", CreatedAtUtc = now, CreatedBy = "SEEDER" },
                new() { TenantId = tenantId, Key = "JWT_EXPIRY_MINUTES", Value = "60", Scope = "GLOBAL", Description = "JWT access token expiry in minutes", CreatedAtUtc = now, CreatedBy = "SEEDER" }
            };

            await context.ConfigValues.AddRangeAsync(configs);
            await context.SaveChangesAsync();
        }

        // 2. Seed Granular Permissions (Rule 03)
        var hasPermissions = await context.Permissions.AnyAsync();
        if (!hasPermissions)
        {
            var permissions = new List<Permission>
            {
                new() { Key = "users.view", Module = "users", Description = "View users list and details", IsActive = true, DisplayOrder = 1 },
                new() { Key = "users.create", Module = "users", Description = "Create new users", IsActive = true, DisplayOrder = 2 },
                new() { Key = "users.edit", Module = "users", Description = "Modify existing users", IsActive = true, DisplayOrder = 3 },
                new() { Key = "users.delete", Module = "users", Description = "Soft-delete users", IsActive = true, DisplayOrder = 4 }
            };

            await context.Permissions.AddRangeAsync(permissions);
            await context.SaveChangesAsync();
        }

        // 3. Seed Roles
        var hasRoles = await context.Roles.AnyAsync();
        if (!hasRoles)
        {
            var superAdminRole = new Role
            {
                TenantId = tenantId,
                Code = "SuperAdmin",
                Name = "Super Admin",
                Description = "System-level administrator with full access.",
                IsActive = true,
                IsSystem = true,
                DisplayOrder = 1,
                CreatedAtUtc = now,
                CreatedBy = "SEEDER"
            };

            var userRole = new Role
            {
                TenantId = tenantId,
                Code = "User",
                Name = "Standard User",
                Description = "Default application user.",
                IsActive = true,
                IsSystem = false,
                DisplayOrder = 2,
                CreatedAtUtc = now,
                CreatedBy = "SEEDER"
            };

            await context.Roles.AddRangeAsync(superAdminRole, userRole);
            await context.SaveChangesAsync();

            // Link all permissions to SuperAdmin
            var allPermissions = await context.Permissions.ToListAsync();
            foreach (var perm in allPermissions)
            {
                await context.RolePermissions.AddAsync(new RolePermission
                {
                    RoleId = superAdminRole.Id,
                    PermissionId = perm.Id,
                    AssignedAtUtc = now
                });
            }

            // Link users.view to standard User role
            var viewUsersPerm = allPermissions.First(p => p.Key == "users.view");
            await context.RolePermissions.AddAsync(new RolePermission
            {
                RoleId = userRole.Id,
                PermissionId = viewUsersPerm.Id,
                AssignedAtUtc = now
            });

            await context.SaveChangesAsync();
        }

        // 4. Seed Bootstrap Admin User (Rule 03 / Bootstrap Admin Rule)
        var hasAdmin = await context.Users.AnyAsync(u => u.Email == "admin@company.com");
        if (!hasAdmin)
        {
            // Seed a single bootstrap admin record
            var adminUser = new User
            {
                TenantId = tenantId,
                FirstName = "System",
                LastName = "Admin",
                Email = "admin@company.com",
                // Initial temporary password seeder - must reset on first login
                PasswordHash = passwordHasher.Hash("TempAdminPass123!"),
                HashAlgorithm = passwordHasher.AlgorithmName,
                IsActive = true,
                AccountStatus = "Active",
                MustChangePassword = true,
                CreatedAtUtc = now,
                CreatedBy = "SEEDER"
            };

            await context.Users.AddAsync(adminUser);
            await context.SaveChangesAsync();

            // Link to SuperAdmin Role
            var superAdminRole = await context.Roles.FirstAsync(r => r.Code == "SuperAdmin");
            await context.UserRoles.AddAsync(new UserRole
            {
                UserId = adminUser.Id,
                RoleId = superAdminRole.Id,
                AssignedAtUtc = now,
                AssignedBy = "SEEDER"
            });

            await context.SaveChangesAsync();
        }
    }
}
// Note: Initial seeder runs password hash using standard IPasswordHasher (Argon2id) per Rule 03 / AL4.
