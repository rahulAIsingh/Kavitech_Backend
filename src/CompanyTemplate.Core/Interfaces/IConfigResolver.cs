namespace CompanyTemplate.Core.Interfaces;

/// <summary>
/// Reads configuration values from cfg.ConfigValue table.
/// All business thresholds, feature settings, and policies must be read through this —
/// never hardcode values.
/// </summary>
public interface IConfigResolver
{
    /// <summary>
    /// Get a typed configuration value by key.
    /// Falls back to GLOBAL scope if no tenant-specific value exists.
    /// </summary>
    /// <param name="key">Config key in UPPER_SNAKE_CASE.</param>
    /// <param name="tenantId">Optional tenant scope. If null, reads GLOBAL only.</param>
    /// <returns>The parsed value, or default(T) if not found.</returns>
    Task<T?> GetAsync<T>(string key, Guid? tenantId = null);

    /// <summary>
    /// Get a string configuration value by key.
    /// </summary>
    Task<string?> GetStringAsync(string key, Guid? tenantId = null);
}
