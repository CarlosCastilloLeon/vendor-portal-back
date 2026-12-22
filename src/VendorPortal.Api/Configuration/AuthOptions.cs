namespace VendorPortal.Api.Configuration;

/// <summary>Configuración de emisión y validación de tokens JWT (sección "Jwt").</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "vendor-portal-back";
    public string Audience { get; set; } = "vendor-portal-frontend";

    /// <summary>
    /// Clave simétrica de firma. En producción debe venir de una variable de
    /// entorno o secreto (Jwt__SigningKey), nunca del repositorio.
    /// </summary>
    public string SigningKey { get; set; } = string.Empty;

    public int ExpirationHours { get; set; } = 8;
}

/// <summary>
/// Usuario demo temporal (sección "DemoUser"), mientras no exista base de
/// datos. La contraseña se guarda solo como hash PBKDF2 con salt.
/// </summary>
public sealed class DemoUserOptions
{
    public const string SectionName = "DemoUser";

    public string Id { get; set; } = "DEMO-001";
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string[] Roles { get; set; } = [];

    /// <summary>Salt PBKDF2 en base64.</summary>
    public string PasswordSalt { get; set; } = string.Empty;

    /// <summary>Hash PBKDF2-SHA256 de la contraseña, en base64.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    public int PasswordIterations { get; set; } = 100_000;
}

/// <summary>Orígenes permitidos para CORS (sección "Cors").</summary>
public sealed class CorsOptions
{
    public const string SectionName = "Cors";

    public string[] AllowedOrigins { get; set; } = [];
}
