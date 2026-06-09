namespace CompanyTemplate.Core.Interfaces;

/// <summary>
/// Password hashing abstraction. Default implementation uses Argon2id.
/// Stores hash algorithm name alongside the hash for per-password migration support.
/// </summary>
public interface IPasswordHasher
{
    /// <summary>
    /// Hash a plaintext password. Returns the hash string.
    /// </summary>
    string Hash(string password);

    /// <summary>
    /// Verify a plaintext password against a stored hash.
    /// </summary>
    bool Verify(string password, string storedHash);

    /// <summary>
    /// The algorithm name stored alongside the hash (e.g., "ARGON2ID").
    /// </summary>
    string AlgorithmName { get; }
}
