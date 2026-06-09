using System.ComponentModel.DataAnnotations.Schema;

namespace CompanyTemplate.Core.Entities.Auth;

/// <summary>
/// Join table: maps Users to Roles. Stored in auth.UserRole table.
/// </summary>
[Table("UserRole", Schema = "auth")]
public class UserRole
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int RoleId { get; set; }
    public Role Role { get; set; } = null!;

    public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;

    public string AssignedBy { get; set; } = string.Empty;
}
