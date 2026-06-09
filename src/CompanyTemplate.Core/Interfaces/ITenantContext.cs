namespace CompanyTemplate.Core.Interfaces;

/// <summary>
/// Provides access to the resolved tenant context.
/// For single-tenant: returns a fixed TenantId from configuration.
/// For multi-tenant: replace implementation with hostname-based resolution.
/// </summary>
public interface ITenantContext
{
    /// <summary>
    /// The resolved TenantId for the current request.
    /// </summary>
    Guid TenantId { get; }
}
