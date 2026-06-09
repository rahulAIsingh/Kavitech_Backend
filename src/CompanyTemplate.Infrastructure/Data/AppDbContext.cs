using CompanyTemplate.Core.Entities;
using CompanyTemplate.Core.Entities.Audit;
using CompanyTemplate.Core.Entities.Auth;
using CompanyTemplate.Core.Entities.Config;
using CompanyTemplate.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CompanyTemplate.Infrastructure.Data;

/// <summary>
/// Application database context with:
/// - Automatic TenantId + IsDeleted global query filters
/// - Automatic audit column population on SaveChanges
/// - Schema-separated entity configuration
/// </summary>
public class AppDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserAccessor _currentUser;

    public AppDbContext(
        DbContextOptions<AppDbContext> options,
        ITenantContext tenantContext,
        ICurrentUserAccessor currentUser)
        : base(options)
    {
        _tenantContext = tenantContext;
        _currentUser = currentUser;
    }

    // Auth schema
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    // Config schema
    public DbSet<ConfigValue> ConfigValues => Set<ConfigValue>();
    public DbSet<FeatureFlag> FeatureFlags => Set<FeatureFlag>();

    // Audit schema
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // --- Schema configuration ---
        modelBuilder.Entity<User>().ToTable("User", "auth");
        modelBuilder.Entity<Role>().ToTable("Role", "auth");
        modelBuilder.Entity<Permission>().ToTable("Permission", "auth");
        modelBuilder.Entity<UserRole>().ToTable("UserRole", "auth");
        modelBuilder.Entity<RolePermission>().ToTable("RolePermission", "auth");
        modelBuilder.Entity<ConfigValue>().ToTable("ConfigValue", "cfg");
        modelBuilder.Entity<FeatureFlag>().ToTable("FeatureFlag", "cfg");
        modelBuilder.Entity<AuditLog>().ToTable("AuditLog", "audit");

        // --- Composite keys for join tables ---
        modelBuilder.Entity<UserRole>()
            .HasKey(ur => new { ur.UserId, ur.RoleId });

        modelBuilder.Entity<RolePermission>()
            .HasKey(rp => new { rp.RoleId, rp.PermissionId });

        // --- Relationships ---
        modelBuilder.Entity<UserRole>()
            .HasOne(ur => ur.User)
            .WithMany(u => u.UserRoles)
            .HasForeignKey(ur => ur.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<UserRole>()
            .HasOne(ur => ur.Role)
            .WithMany(r => r.UserRoles)
            .HasForeignKey(ur => ur.RoleId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RolePermission>()
            .HasOne(rp => rp.Role)
            .WithMany(r => r.RolePermissions)
            .HasForeignKey(rp => rp.RoleId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RolePermission>()
            .HasOne(rp => rp.Permission)
            .WithMany(p => p.RolePermissions)
            .HasForeignKey(rp => rp.PermissionId)
            .OnDelete(DeleteBehavior.Cascade);

        // --- Global Query Filters ---
        // Automatically exclude soft-deleted records from all queries.
        // For multi-tenancy upgrade: uncomment the TenantId filter.

        modelBuilder.Entity<User>()
            .HasQueryFilter(e => !e.IsDeleted);
        // Multi-tenant upgrade: .HasQueryFilter(e => !e.IsDeleted && e.TenantId == _tenantContext.TenantId);

        modelBuilder.Entity<Role>()
            .HasQueryFilter(e => !e.IsDeleted);

        // --- Indexes ---
        modelBuilder.Entity<User>()
            .HasIndex(u => new { u.TenantId, u.Email })
            .IsUnique()
            .HasDatabaseName("IX_User_TenantId_Email");

        modelBuilder.Entity<User>()
            .HasIndex(u => new { u.TenantId, u.IsDeleted, u.AccountStatus })
            .HasDatabaseName("IX_User_TenantId_IsDeleted_Status");

        modelBuilder.Entity<Role>()
            .HasIndex(r => new { r.TenantId, r.Code })
            .IsUnique()
            .HasDatabaseName("IX_Role_TenantId_Code");

        modelBuilder.Entity<Permission>()
            .HasIndex(p => p.Key)
            .IsUnique()
            .HasDatabaseName("IX_Permission_Key");

        modelBuilder.Entity<ConfigValue>()
            .HasIndex(c => new { c.TenantId, c.Key })
            .IsUnique()
            .HasDatabaseName("IX_ConfigValue_TenantId_Key");

        modelBuilder.Entity<FeatureFlag>()
            .HasIndex(f => new { f.TenantId, f.Key })
            .IsUnique()
            .HasDatabaseName("IX_FeatureFlag_TenantId_Key");

        // --- Column type specifications ---
        modelBuilder.Entity<User>().Property(u => u.RowVersion).IsRowVersion();
        modelBuilder.Entity<Role>().Property(r => r.RowVersion).IsRowVersion();

        modelBuilder.Entity<AuditLog>().Property(a => a.BeforeValue).HasColumnType("nvarchar(max)");
        modelBuilder.Entity<AuditLog>().Property(a => a.AfterValue).HasColumnType("nvarchar(max)");
    }

    /// <summary>
    /// Overrides SaveChangesAsync to automatically populate audit columns.
    /// Developers NEVER need to set CreatedAtUtc, UpdatedAtUtc, CreatedBy, UpdatedBy manually.
    /// </summary>
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.UserId?.ToString() ?? "SYSTEM";
        var tenantId = _tenantContext.TenantId;
        var now = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAtUtc = now;
                    entry.Entity.CreatedBy = userId;
                    entry.Entity.TenantId = tenantId;
                    break;

                case EntityState.Modified:
                    entry.Entity.UpdatedAtUtc = now;
                    entry.Entity.UpdatedBy = userId;
                    // Prevent modification of creation audit fields
                    entry.Property(e => e.CreatedAtUtc).IsModified = false;
                    entry.Property(e => e.CreatedBy).IsModified = false;
                    entry.Property(e => e.TenantId).IsModified = false;
                    break;

                case EntityState.Deleted:
                    // Convert hard deletes to soft deletes for BaseEntity types
                    entry.State = EntityState.Modified;
                    entry.Entity.IsDeleted = true;
                    entry.Entity.DeletedAtUtc = now;
                    entry.Entity.DeletedBy = userId;
                    entry.Entity.UpdatedAtUtc = now;
                    entry.Entity.UpdatedBy = userId;
                    break;
            }
        }

        return await base.SaveChangesAsync(cancellationToken);
    }
}
