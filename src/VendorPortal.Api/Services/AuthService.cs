using Microsoft.Extensions.Options;
using VendorPortal.Api.Configuration;
using VendorPortal.Api.Models;

namespace VendorPortal.Api.Services;

/// <summary>
/// Autenticación contra el usuario demo de configuración.
/// Cuando exista base de datos, esta clase se reemplaza por la consulta de
/// usuarios sin cambiar el contrato del controlador.
/// </summary>
public sealed class AuthService(IOptions<DemoUserOptions> demoUserOptions)
{
    private readonly DemoUserOptions _demoUser = demoUserOptions.Value;

    /// <summary>
    /// Devuelve el usuario si las credenciales son válidas; null en caso
    /// contrario, sin revelar si falló el usuario o la contraseña.
    /// </summary>
    public AuthenticatedUser? ValidateCredentials(string username, string password)
    {
        var usernameMatches = string.Equals(
            username.Trim(),
            _demoUser.Username,
            StringComparison.OrdinalIgnoreCase);

        // Se verifica el hash siempre, también si el usuario no coincide,
        // para no filtrar por tiempo de respuesta qué parte falló.
        var passwordMatches = PasswordHasher.Verify(
            password,
            _demoUser.PasswordSalt,
            _demoUser.PasswordHash,
            _demoUser.PasswordIterations);

        if (!usernameMatches || !passwordMatches)
        {
            return null;
        }

        return new AuthenticatedUser(
            _demoUser.Id,
            _demoUser.Username,
            _demoUser.DisplayName,
            _demoUser.Email,
            _demoUser.Roles);
    }
}
