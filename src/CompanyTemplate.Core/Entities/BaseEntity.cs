using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CompanyTemplate.Core.Entities;

/// <summary>
/// Base entity class for all tenant-owned business records.
/// Provides mandatory audit columns, soft delete, concurrency control, and tenant isolation.
/// Every new entity MUST inherit from this class.
/// </summary>
public abstract class BaseEntity
{
    [Key]
    public int Id { get; set; }

    /// <summary>
    /// Tenant discriminator. Defaults to a fixed value for single-tenant projects.
    /// When upgrading to multi-tenancy, this is already in place — no schema change needed.
    /// </summary>
    public Guid TenantId { get; set; }

    /// <summary>
    /// Soft delete flag. Records with IsDeleted = true are excluded by the global query filter.
    /// </summary>
    public bool IsDeleted { get; set; } = false;

    /// <summary>
    /// UTC timestamp of record creation. Auto-populated by DbContext.SaveChangesAsync().
    /// </summary>
    public DateTime CreatedAtUtc { get; set; }

    /// <summary>
    /// UserId or "SYSTEM" who created the record. Auto-populated by DbContext.SaveChangesAsync().
    /// </summary>
    [MaxLength(100)]
    public string CreatedBy { get; set; } = string.Empty;

    /// <summary>
    /// UTC timestamp of last update. Auto-populated by DbContext.SaveChangesAsync().
    /// </summary>
    public DateTime? UpdatedAtUtc { get; set; }

    /// <summary>
    /// UserId who last updated the record. Auto-populated by DbContext.SaveChangesAsync().
    /// </summary>
    [MaxLength(100)]
    public string? UpdatedBy { get; set; }

    /// <summary>
    /// Concurrency token. EF Core uses this to detect concurrent updates.
    /// </summary>
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    // --- Soft Delete tracking (for GDPR three-state model) ---

    public DateTime? DeletedAtUtc { get; set; }

    [MaxLength(100)]
    public string? DeletedBy { get; set; }

    public DateTime? AnonymizedAtUtc { get; set; }

    [MaxLength(100)]
    public string? AnonymizedBy { get; set; }
}
