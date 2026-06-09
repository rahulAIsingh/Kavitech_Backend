using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CompanyTemplate.Core.Entities.Auth;

/// <summary>
/// Represents a granular permission. Format: module.entity.action
/// Stored in auth.Permission table.
/// </summary>
[Table("Permission", Schema = "auth")]
public class Permission
{
    [Key]
    public int Id { get; set; }

    /// <summary>
    /// The permission key in format: module.entity.action
    /// Example: "users.profile.view", "orders.invoice.delete"
    /// </summary>
    [MaxLength(200)]
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// Module this permission belongs to (e.g., "users", "orders").
    /// </summary>
    [MaxLength(100)]
    public string Module { get; set; } = string.Empty;

    [MaxLength(200)]
    public string Description { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public int DisplayOrder { get; set; }

    // Navigation properties
    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}
