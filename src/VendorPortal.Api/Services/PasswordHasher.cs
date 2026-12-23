using System.Security.Cryptography;

namespace VendorPortal.Api.Services;

/// <summary>Hash PBKDF2 listo para guardar: salt y hash en base64 e iteraciones.</summary>
public sealed record PasswordHash(string SaltBase64, string HashBase64, int Iterations);

/// <summary>
/// Hash y verificación de secretos con PBKDF2-SHA256 (contraseñas y
/// respuesta secreta de la solicitud de usuario) y comparación en
/// tiempo constante.
/// </summary>
public static class PasswordHasher
{
    private const int HashSizeBytes = 32;
    private const int SaltSizeBytes = 16;

    /// <summary>Mismo orden de iteraciones que el usuario demo (AuthOptions).</summary>
    public const int DefaultIterations = 100_000;

    /// <summary>Genera un hash nuevo con salt aleatorio; nunca guarda el texto plano.</summary>
    public static PasswordHash Hash(string secret, int iterations = DefaultIterations)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSizeBytes);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            secret,
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            HashSizeBytes);
        return new PasswordHash(
            Convert.ToBase64String(salt),
            Convert.ToBase64String(hash),
            iterations);
    }

    public static bool Verify(string password, string saltBase64, string hashBase64, int iterations)
    {
        if (string.IsNullOrEmpty(saltBase64) || string.IsNullOrEmpty(hashBase64) || iterations <= 0)
        {
            return false;
        }

        byte[] salt;
        byte[] expectedHash;
        try
        {
            salt = Convert.FromBase64String(saltBase64);
            expectedHash = Convert.FromBase64String(hashBase64);
        }
        catch (FormatException)
        {
            return false;
        }

        var actualHash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            HashSizeBytes);

        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }
}
