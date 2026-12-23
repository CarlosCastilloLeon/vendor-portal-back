using System.Globalization;
using System.Text.RegularExpressions;
using VendorPortal.Api.Models;
using VendorPortal.Api.Repositories;

namespace VendorPortal.Api.Services;

/// <summary>Resultado de crear una solicitud: creada o error del contrato.</summary>
public sealed record UserRequestResult(
    UserRequestCreatedResponse? Created,
    int ErrorStatus,
    string? ErrorCode,
    string? ErrorMessage,
    ApiFieldError[]? ErrorFields)
{
    public bool IsSuccess => Created is not null;

    public static UserRequestResult Success(UserRequestCreatedResponse created) =>
        new(created, 0, null, null, null);

    public static UserRequestResult Error(
        int status, string code, string message, ApiFieldError[] fields) =>
        new(null, status, code, message, fields);
}

/// <summary>
/// Alta pública de solicitud de nuevo usuario (POST /api/user-requests).
/// Orden igual que la simulación del frontend: validación de campos
/// (400), captcha (422) y email duplicado (409). Email con el patrón
/// estándar del frontend (normalizado a minúsculas antes de validar,
/// guardar y comparar duplicados) y telephone solo dígitos con un
/// único '+' inicial opcional. Todas las demás propiedades
/// capturables tienen máximo 40 caracteres (conservando sus mínimos). La respuesta secreta se guarda solo
/// como hash PBKDF2 y nunca se devuelve; el captcha no se guarda ni
/// se devuelve.
/// </summary>
public sealed partial class UserRequestService(
    IUserRequestRepository repository,
    DemoCaptchaValidator captchaValidator)
{
    private static readonly string[] AllowedLanguages = ["pt", "es", "en"];

    public UserRequestResult Create(CreateUserRequestRequest? request)
    {
        request ??= new CreateUserRequestRequest(
            null, null, null, null, null, null, null, null, null, null, null);

        var contactName = Nullable(request.ContactName);
        var fullName = Trim(request.FullName);
        var companyName = Trim(request.CompanyName);
        var companyTaxId = Trim(request.CompanyTaxId);
        var department = Nullable(request.Department);
        var email = Trim(request.Email).ToLowerInvariant();
        var telephone = Trim(request.Telephone);
        var preferredLanguage = Trim(request.PreferredLanguage);
        var secretQuestion = Trim(request.SecretQuestion);
        var secretAnswer = Trim(request.SecretAnswer);
        var captchaCode = Trim(request.CaptchaCode);

        var fields = new List<ApiFieldError>();
        CheckLength(fields, "contactName", contactName, required: false, min: 0, max: 40);
        CheckLength(fields, "fullName", fullName, required: true, min: 3, max: 40);
        CheckLength(fields, "companyName", companyName, required: true, min: 2, max: 40);
        // El formato del ID fiscal depende del país (CNPJ u otro): aquí
        // solo se exige presencia; la unicidad por empresa queda para
        // cuando exista base de datos.
        CheckLength(fields, "companyTaxId", companyTaxId, required: true, min: 1, max: 40);
        CheckLength(fields, "department", department, required: false, min: 0, max: 40);
        if (CheckLength(fields, "email", email, required: true, min: 1, max: 254)
            && !EmailRegex().IsMatch(email))
        {
            fields.Add(new ApiFieldError("email", "INVALID_EMAIL", "Invalid email format"));
        }
        if (telephone.Length == 0)
        {
            fields.Add(new ApiFieldError(
                "telephone", "REQUIRED", "Field is required"));
        }
        else if (!TelephoneRegex().IsMatch(telephone))
        {
            fields.Add(new ApiFieldError(
                "telephone", "INVALID_TELEPHONE", "Invalid telephone format"));
        }
        if (preferredLanguage.Length == 0)
        {
            fields.Add(new ApiFieldError(
                "preferredLanguage", "REQUIRED", "Field is required"));
        }
        else if (!AllowedLanguages.Contains(preferredLanguage))
        {
            fields.Add(new ApiFieldError(
                "preferredLanguage", "INVALID_LANGUAGE", "Language must be pt, es or en"));
        }
        CheckLength(fields, "secretQuestion", secretQuestion, required: true, min: 5, max: 40);
        CheckLength(fields, "secretAnswer", secretAnswer, required: true, min: 2, max: 40);
        // Máximo 40 como el resto de campos capturables (el demo es
        // "1234"). Al pasar al proveedor captcha real habrá que revisar
        // este límite: su token podría exceder los 40 caracteres.
        CheckLength(fields, "captchaCode", captchaCode, required: true, min: 1, max: 40);

        if (fields.Count > 0)
        {
            return UserRequestResult.Error(
                StatusCodes.Status400BadRequest,
                "VALIDATION_ERROR",
                "Validation failed",
                fields.ToArray());
        }

        if (!captchaValidator.IsValid(captchaCode))
        {
            return UserRequestResult.Error(
                StatusCodes.Status422UnprocessableEntity,
                "CAPTCHA_INVALID",
                "Captcha verification failed",
                [new ApiFieldError("captchaCode", "CAPTCHA_INVALID", "Incorrect captcha code")]);
        }

        var secretHash = PasswordHasher.Hash(secretAnswer);
        var record = repository.TryInsert(new UserRequestInsert(
            ContactName: contactName,
            FullName: fullName,
            CompanyName: companyName,
            CompanyTaxId: companyTaxId,
            Department: department,
            Email: email,
            Telephone: telephone,
            PreferredLanguage: preferredLanguage,
            SecretQuestion: secretQuestion,
            SecretAnswerSalt: secretHash.SaltBase64,
            SecretAnswerHash: secretHash.HashBase64,
            SecretAnswerIterations: secretHash.Iterations));
        if (record is null)
        {
            return UserRequestResult.Error(
                StatusCodes.Status409Conflict,
                "EMAIL_ALREADY_REGISTERED",
                "Email already registered",
                [new ApiFieldError(
                    "email", "EMAIL_ALREADY_REGISTERED", "Email already registered")]);
        }

        return UserRequestResult.Success(new UserRequestCreatedResponse(
            Id: record.Id,
            RequestNumber: record.RequestNumber,
            Status: record.Status,
            CreatedAt: record.CreatedAt.UtcDateTime.ToString(
                "yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture),
            ContactName: record.ContactName,
            FullName: record.FullName,
            CompanyName: record.CompanyName,
            CompanyTaxId: record.CompanyTaxId,
            Department: record.Department,
            Email: record.Email,
            Telephone: record.Telephone,
            PreferredLanguage: record.PreferredLanguage,
            SecretQuestion: record.SecretQuestion));
    }

    /// <summary>
    /// Agrega REQUIRED / TOO_SHORT / TOO_LONG según corresponda y
    /// devuelve true si el valor puede seguir a validaciones de formato.
    /// </summary>
    private static bool CheckLength(
        List<ApiFieldError> fields,
        string field,
        string? value,
        bool required,
        int min,
        int max)
    {
        if (string.IsNullOrEmpty(value))
        {
            if (required)
            {
                fields.Add(new ApiFieldError(field, "REQUIRED", "Field is required"));
            }
            return false;
        }
        if (value.Length < min)
        {
            fields.Add(new ApiFieldError(
                field, "TOO_SHORT", $"Must be at least {min} characters"));
            return false;
        }
        if (value.Length > max)
        {
            fields.Add(new ApiFieldError(
                field, "TOO_LONG", $"Must be at most {max} characters"));
            return false;
        }
        return true;
    }

    private static string Trim(string? value) => (value ?? string.Empty).Trim();

    private static string? Nullable(string? value)
    {
        var trimmed = Trim(value);
        return trimmed.Length == 0 ? null : trimmed;
    }

    // Patrón estándar pedido para el email, el mismo del frontend.
    // Se aplica sobre el valor ya normalizado a minúsculas, por eso
    // las clases solo llevan minúsculas. Ojo: el TLD queda en 2 a 4
    // letras, así que dominios como ".example" no pasan.
    [GeneratedRegex(@"^[a-z0-9._%+-]+@[a-z0-9.-]+\.[a-z]{2,4}$")]
    private static partial Regex EmailRegex();

    // Solo dígitos (1 a 15) con un único '+' opcional al inicio: sin
    // espacios, guiones, paréntesis ni letras. ECMAScript hace que
    // \d sea solo 0-9, igual que en el frontend (en .NET, sin esa
    // opción, \d también acepta dígitos Unicode de otros alfabetos).
    [GeneratedRegex(@"^\+?\d{1,15}$", RegexOptions.ECMAScript)]
    private static partial Regex TelephoneRegex();
}
