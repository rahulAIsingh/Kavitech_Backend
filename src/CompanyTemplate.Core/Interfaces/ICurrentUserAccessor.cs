namespace CompanyTemplate.Core.Interfaces;

/// <summary>
/// Provides access to the current authenticated user's identity from JWT claims.
/// Inject this into services and controllers — never read UserId from request body.
/// </summary>
public interface ICurrentUserAccessor
{
    /// <summary>
    /// The authenticated user's ID. Returns null if not authenticated.
    /// </summary>
    int? UserId { get; }

    /// <summary>
    /// The authenticated user's email from JWT claims.
    /// </summary>
    string? Email { get; }

    /// <summary>
    /// Whether the current request is authenticated.
    /// </summary>
    bool IsAuthenticated { get; }
}
