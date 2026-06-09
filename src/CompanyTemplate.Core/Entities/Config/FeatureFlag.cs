using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CompanyTemplate.Core.Entities.Config;

/// <summary>
/// Database-driven feature flag. Stored in cfg.FeatureFlag table.
/// New modules should start with IsEnabled = false until verified.
/// </summary>
[Table("FeatureFlag", Schema = "cfg")]
public class FeatureFlag
{
    [Key]
    public int Id { get; set; }

    public Guid TenantId { get; set; }

    [MaxLength(200)]
    public string Key { get; set; } = string.Empty;

    public bool IsEnabled { get; set; } = false;

    [MaxLength(500)]
    public string? Description { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    [MaxLength(100)]
    public string CreatedBy { get; set; } = string.Empty;

    public DateTime? UpdatedAtUtc { get; set; }

    [MaxLength(100)]
    public string? UpdatedBy { get; set; }
}
