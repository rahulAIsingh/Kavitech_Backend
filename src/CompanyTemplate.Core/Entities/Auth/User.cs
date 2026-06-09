using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CompanyTemplate.Core.Entities.Auth;

/// <summary>
/// Represents an application user. Stored in auth.User table.
/// </summary>
[Table("User", Schema = "auth")]
public class User : BaseEntity
{
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(500)]
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>
    /// Tracks which hashing algorithm was used (e.g., "ARGON2ID", "BCRYPT").
    /// Allows per-password algorithm migration without a full reset.
    /// </summary>
    [MaxLength(50)]
    public string HashAlgorithm { get; set; } = "ARGON2ID";

    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Account status: Active, Pending, TempLocked, Suspended, Disabled, SoftDeleted
    /// </summary>
    [MaxLength(50)]
    public string AccountStatus { get; set; } = "Pending";

    public bool MustChangePassword { get; set; } = true;

    public int FailedLoginAttempts { get; set; } = 0;

    public DateTime? LockedUntilUtc { get; set; }

    public DateTime? LastLoginAtUtc { get; set; }

    [MaxLength(500)]
    public string? RefreshToken { get; set; }

    public DateTime? RefreshTokenExpiresAtUtc { get; set; }

    // Navigation properties
    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}
