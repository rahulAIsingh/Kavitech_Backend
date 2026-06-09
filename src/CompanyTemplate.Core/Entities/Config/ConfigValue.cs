using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CompanyTemplate.Core.Entities.Config;

/// <summary>
/// Database-driven configuration value. Stored in cfg.ConfigValue table.
/// Use IConfigResolver to read values — never access this table directly from controllers.
/// </summary>
[Table("ConfigValue", Schema = "cfg")]
public class ConfigValue
{
    [Key]
    public int Id { get; set; }

    public Guid TenantId { get; set; }

    /// <summary>
    /// Configuration key in UPPER_SNAKE_CASE format.
    /// Example: "JWT_EXPIRY_MINUTES", "PASSWORD_MIN_LENGTH"
    /// </summary>
    [MaxLength(200)]
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// The configuration value stored as string. Parse to target type via IConfigResolver.
    /// </summary>
    [MaxLength(2000)]
    public string Value { get; set; } = string.Empty;

    /// <summary>
    /// Scope: GLOBAL, TENANT, MODULE
    /// </summary>
    [MaxLength(50)]
    public string Scope { get; set; } = "GLOBAL";

    [MaxLength(500)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; }

    [MaxLength(100)]
    public string CreatedBy { get; set; } = string.Empty;

    public DateTime? UpdatedAtUtc { get; set; }

    [MaxLength(100)]
    public string? UpdatedBy { get; set; }
}
