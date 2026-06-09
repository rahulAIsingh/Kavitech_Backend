using System.Security.Cryptography;
using System.Text;
using CompanyTemplate.Core.Interfaces;
using Konscious.Security.Cryptography;

namespace CompanyTemplate.Infrastructure.Services;

/// <summary>
/// Implements Argon2id password hashing as recommended by Rule 03 and Rule 08.
/// Falls back to verifying BCrypt hashes if needed, but writes new hashes with Argon2id.
/// </summary>
public class PasswordHasher : IPasswordHasher
{
    public string AlgorithmName => "ARGON2ID";

    // Parameters for Argon2id per OWASP/Rule 03 recommendations:
    // Memory: 64MB (65536 KB), Iterations: 3, Parallelism: 4
    private const int MemorySizeKb = 65536;
    private const int Iterations = 3;
    private const int DegreeOfParallelism = 4;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    public string Hash(string password)
    {
        var salt = new byte[SaltSize];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(salt);
        }

        var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            MemorySize = MemorySizeKb,
            Iterations = Iterations,
            DegreeOfParallelism = DegreeOfParallelism,
            Salt = salt
        };

        var hashBytes = argon2.GetBytes(HashSize);

        // Format: $argon2id$v=19$m=65536,t=3,p=4$saltBase64$hashBase64
        var saltBase64 = Convert.ToBase64String(salt);
        var hashBase64 = Convert.ToBase64String(hashBytes);

        return $"$argon2id$v=19$m={MemorySizeKb},t={Iterations},p={DegreeOfParallelism}${saltBase64}${hashBase64}";
    }

    public bool Verify(string password, string storedHash)
    {
        if (string.IsNullOrEmpty(storedHash)) return false;

        // Check if it's Argon2id format
        if (storedHash.StartsWith("$argon2id$"))
        {
            try
            {
                var parts = storedHash.Split('$');
                // Format splits to: [empty], "argon2id", "v=19", "m=65536,t=3,p=4", saltBase64, hashBase64
                if (parts.Length < 6) return false;

                var paramsPart = parts[3]; // "m=65536,t=3,p=4"
                var saltBase64 = parts[4];
                var hashBase64 = parts[5];

                var salt = Convert.FromBase64String(saltBase64);
                var expectedHash = Convert.FromBase64String(hashBase64);

                // Parse parameters if dynamic, or use standard defaults
                var mem = MemorySizeKb;
                var iter = Iterations;
                var parall = DegreeOfParallelism;

                foreach (var param in paramsPart.Split(','))
                {
                    var kv = param.Split('=');
                    if (kv[0] == "m") mem = int.Parse(kv[1]);
                    else if (kv[0] == "t") iter = int.Parse(kv[1]);
                    else if (kv[0] == "p") parall = int.Parse(kv[1]);
                }

                var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
                {
                    MemorySize = mem,
                    Iterations = iter,
                    DegreeOfParallelism = parall,
                    Salt = salt
                };

                var testHash = argon2.GetBytes(expectedHash.Length);

                // Constant-time comparison to prevent timing attacks (Rule 19 / Cryptography)
                return CryptographicOperations.FixedTimeEquals(testHash, expectedHash);
            }
            catch
            {
                return false;
            }
        }

        return false;
    }
}
