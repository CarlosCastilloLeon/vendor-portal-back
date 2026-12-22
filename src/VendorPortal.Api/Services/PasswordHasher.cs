using System.Security.Cryptography;

namespace VendorPortal.Api.Services;

/// <summary>Verificación de contraseñas con PBKDF2-SHA256 y comparación en tiempo constante.</summary>
public static class PasswordHasher
{
    private const int HashSizeBytes = 32;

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
