using System.ComponentModel.DataAnnotations.Schema;

namespace CompanyTemplate.Core.Entities.Auth;

/// <summary>
/// Join table: maps Roles to Permissions. Stored in auth.RolePermission table.
/// </summary>
[Table("RolePermission", Schema = "auth")]
public class RolePermission
{
    public int RoleId { get; set; }
    public Role Role { get; set; } = null!;

    public int PermissionId { get; set; }
    public Permission Permission { get; set; } = null!;

    public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;
}
