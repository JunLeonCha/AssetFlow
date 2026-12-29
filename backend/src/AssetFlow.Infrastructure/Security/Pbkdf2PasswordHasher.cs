using System.Security.Cryptography;
using AssetFlow.Application.Identity.Ports;

namespace AssetFlow.Infrastructure.Security;

/// <summary>
/// Hachage PBKDF2-HMAC-SHA256 avec sel aléatoire. Format : <c>pbkdf2-sha256$iterations$sel$hash</c>,
/// ce qui permet de relever le nombre d'itérations plus tard sans casser les mots de passe existants.
/// </summary>
internal sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const string Prefix = "pbkdf2-sha256";
    private const int Iterations = 600_000;
    private const int SaltSize = 16;
    private const int KeySize = 32;

    private static readonly Lazy<string> DummyHash = new(() => HashWithIterations(
        "dummy-password-for-timing-only",
        Iterations));

    public string Hash(string password) => HashWithIterations(password, Iterations);

    public bool Verify(string password, string passwordHash)
    {
        var parts = passwordHash.Split('$');
        if (parts.Length != 4 || parts[0] != Prefix || !int.TryParse(parts[1], out var iterations))
        {
            return false;
        }

        var salt = Convert.FromBase64String(parts[2]);
        var expected = Convert.FromBase64String(parts[3]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);

        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    public void VerifyAgainstDummy(string password) => Verify(password, DummyHash.Value);

    private static string HashWithIterations(string password, int iterations)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, KeySize);

        return $"{Prefix}${iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(key)}";
    }
}
