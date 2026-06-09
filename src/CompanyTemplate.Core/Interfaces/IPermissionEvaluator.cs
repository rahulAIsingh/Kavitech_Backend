namespace CompanyTemplate.Core.Interfaces;

/// <summary>
/// Evaluates whether a user has a specific permission.
/// Use this instead of inline role checks (if role == "Admin" is a VIOLATION).
/// </summary>
public interface IPermissionEvaluator
{
    /// <summary>
    /// Check if a user has the specified permission key.
    /// </summary>
    /// <param name="userId">The user's ID (from ICurrentUserAccessor).</param>
    /// <param name="permissionKey">Permission key in module.entity.action format.</param>
    /// <returns>True if the user has the permission.</returns>
    Task<bool> HasPermissionAsync(int userId, string permissionKey);

    /// <summary>
    /// Get all permission keys for a user (for returning in login response).
    /// </summary>
    Task<List<string>> GetUserPermissionsAsync(int userId);
}
