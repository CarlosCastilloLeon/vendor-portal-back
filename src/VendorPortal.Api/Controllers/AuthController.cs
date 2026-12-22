using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VendorPortal.Api.Models;
using VendorPortal.Api.Services;

namespace VendorPortal.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(AuthService authService, JwtTokenService jwtTokenService) : ControllerBase
{
    /// <summary>Valida usuario y contraseña y devuelve el token JWT.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status401Unauthorized)]
    public IActionResult Login([FromBody] LoginRequest? request)
    {
        if (request is null
            || string.IsNullOrWhiteSpace(request.Username)
            || string.IsNullOrEmpty(request.Password))
        {
            return Error(
                StatusCodes.Status400BadRequest,
                "VALIDATION_ERROR",
                "Usuario y contraseña son obligatorios.");
        }

        var user = authService.ValidateCredentials(request.Username, request.Password);
        if (user is null)
        {
            return Error(
                StatusCodes.Status401Unauthorized,
                "INVALID_CREDENTIALS",
                "Usuario o contraseña incorrectos.");
        }

        var (token, expiresAt) = jwtTokenService.CreateToken(user);
        return Ok(new LoginResponse(token, "Bearer", expiresAt, user));
    }

    /// <summary>Devuelve el usuario del token. Endpoint protegido de prueba.</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<AuthenticatedUser>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status401Unauthorized)]
    public IActionResult Me()
    {
        var user = new AuthenticatedUser(
            Id: User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? string.Empty,
            Username: User.FindFirstValue(JwtRegisteredClaimNames.UniqueName) ?? string.Empty,
            DisplayName: User.FindFirstValue(JwtRegisteredClaimNames.Name) ?? string.Empty,
            Email: User.FindFirstValue(JwtRegisteredClaimNames.Email) ?? string.Empty,
            Roles: User.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToArray());

        return Ok(user);
    }

    private ObjectResult Error(int status, string code, string message) =>
        StatusCode(status, new ApiErrorResponse(status, new ApiErrorDetail(code, message)));
}
