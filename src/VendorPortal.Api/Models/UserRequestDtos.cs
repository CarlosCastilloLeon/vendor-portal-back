namespace VendorPortal.Api.Models;

/// <summary>
/// Payload de POST /api/user-requests (contrato
/// docs/api/user-requests-api.md del frontend). Todos los campos llegan
/// como texto nullable para poder validar y reportar cada campo en la
/// forma común de error, en vez del 400 automático de model binding.
/// </summary>
public sealed record CreateUserRequestRequest(
    string? ContactName,
    string? FullName,
    string? CompanyName,
    string? CompanyTaxId,
    string? Department,
    string? Email,
    string? Telephone,
    string? PreferredLanguage,
    string? SecretQuestion,
    string? SecretAnswer,
    string? CaptchaCode);

/// <summary>
/// Respuesta 201 de POST /api/user-requests. Sin secretAnswer ni
/// captchaCode: la respuesta secreta solo se guarda hasheada y el
/// captcha no forma parte del recurso creado.
/// </summary>
public sealed record UserRequestCreatedResponse(
    Guid Id,
    string RequestNumber,
    string Status,
    string CreatedAt,
    string? ContactName,
    string FullName,
    string CompanyName,
    string CompanyTaxId,
    string? Department,
    string Email,
    string Telephone,
    string PreferredLanguage,
    string SecretQuestion);

/// <summary>
/// Error por campo del contrato de user-requests:
/// { field, code, message }. Ojo: Payment Extract usa fields como
/// string[]; este contrato documenta objetos, así que este endpoint
/// sigue su contrato exacto sin cambiar la forma de los demás.
/// </summary>
public sealed record ApiFieldError(string Field, string Code, string Message);

/// <summary>Forma común de error con fields como objetos (user-requests).</summary>
public sealed record FieldErrorApiErrorResponse(int Status, FieldErrorApiErrorDetail Error);

public sealed record FieldErrorApiErrorDetail(
    string Code,
    string Message,
    ApiFieldError[] Fields);
