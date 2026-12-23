namespace VendorPortal.Api.Repositories;

/// <summary>
/// Datos ya validados y normalizados para insertar una solicitud.
/// La respuesta secreta viaja solo como hash PBKDF2 (salt + hash +
/// iteraciones), nunca en texto plano.
/// </summary>
public sealed record UserRequestInsert(
    string? ContactName,
    string FullName,
    string CompanyName,
    string CompanyTaxId,
    string? Department,
    string Email,
    string Telephone,
    string PreferredLanguage,
    string SecretQuestion,
    string SecretAnswerSalt,
    string SecretAnswerHash,
    int SecretAnswerIterations);

/// <summary>Registro interno de la solicitud, con los campos generados.</summary>
public sealed record UserRequestRecord(
    Guid Id,
    string RequestNumber,
    string Status,
    DateTimeOffset CreatedAt,
    string? ContactName,
    string FullName,
    string CompanyName,
    string CompanyTaxId,
    string? Department,
    string Email,
    string Telephone,
    string PreferredLanguage,
    string SecretQuestion,
    string SecretAnswerSalt,
    string SecretAnswerHash,
    int SecretAnswerIterations);

/// <summary>
/// Fuente de datos de las solicitudes de nuevo usuario. Hoy es en
/// memoria; mañana se cambia por base de datos (con índice único en
/// email y secuencia para el folio) sin tocar controlador ni servicio.
/// </summary>
public interface IUserRequestRepository
{
    /// <summary>
    /// Inserta si el email (ya normalizado a minúsculas) no está
    /// registrado y devuelve el registro con id, folio secuencial
    /// UR-AAAA-NNNNNN y createdAt generados. Devuelve null si el email
    /// ya existe. La comprobación de duplicado y la asignación del
    /// folio deben ser atómicas (thread-safe).
    /// </summary>
    UserRequestRecord? TryInsert(UserRequestInsert insert);
}
