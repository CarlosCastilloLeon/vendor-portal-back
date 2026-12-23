namespace VendorPortal.Api.Models;

/// <summary>Payload de POST /api/auth/login.</summary>
public sealed record LoginRequest(string? Username, string? Password);

/// <summary>Datos públicos del usuario autenticado.</summary>
public sealed record AuthenticatedUser(
    string Id,
    string Username,
    string DisplayName,
    string Email,
    string[] Roles);

/// <summary>Respuesta 200 de POST /api/auth/login.</summary>
public sealed record LoginResponse(
    string Token,
    string TokenType,
    DateTimeOffset ExpiresAt,
    AuthenticatedUser User);

/// <summary>Forma común de error: { status, error: { code, message, fields } }.</summary>
public sealed record ApiErrorResponse(int Status, ApiErrorDetail Error);

public sealed record ApiErrorDetail(
    string Code,
    string Message,
    string[]? Fields = null);
