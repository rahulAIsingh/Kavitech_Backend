using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CompanyTemplate.Core.Entities.Auth;

/// <summary>
/// Represents a security role. Stored in auth.Role table.
/// </summary>
[Table("Role", Schema = "auth")]
public class Role : BaseEntity
{
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>
    /// System roles cannot be deleted or modified by users.
    /// </summary>
    public bool IsSystem { get; set; } = false;

    public int DisplayOrder { get; set; }

    // Navigation properties
    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}
