namespace VendorPortal.Api.Repositories;

/// <summary>
/// Solicitudes en memoria (se pierden al reiniciar la API), listas para
/// cambiarse por base de datos detrás de <see cref="IUserRequestRepository"/>.
/// Hay un email sembrado como ya registrado para poder probar el 409.
/// Es demo@schaeffler.com (no .example) porque el patrón de email
/// vigente exige TLD de 2 a 4 letras y ".example" ya no pasa la
/// validación de formato; el usuario demo de login no cambia.
/// </summary>
public sealed class InMemoryUserRequestRepository : IUserRequestRepository
{
    private const string SeededRegisteredEmail = "demo@schaeffler.com";

    private readonly object _lock = new();
    private readonly Dictionary<string, UserRequestRecord> _byEmail =
        new(StringComparer.Ordinal);
    private readonly Dictionary<int, int> _sequenceByYear = new();

    public UserRequestRecord? TryInsert(UserRequestInsert insert)
    {
        // Un solo lock para duplicado + folio: dos altas simultáneas con
        // el mismo email no pueden pasar ambas ni repetir folio.
        lock (_lock)
        {
            if (insert.Email == SeededRegisteredEmail
                || _byEmail.ContainsKey(insert.Email))
            {
                return null;
            }

            var now = DateTimeOffset.UtcNow;
            var sequence = _sequenceByYear.TryGetValue(now.Year, out var last)
                ? last + 1
                : 1;
            _sequenceByYear[now.Year] = sequence;

            var record = new UserRequestRecord(
                Id: Guid.NewGuid(),
                RequestNumber: $"UR-{now.Year}-{sequence:D6}",
                Status: "PENDING_APPROVAL",
                CreatedAt: now,
                ContactName: insert.ContactName,
                FullName: insert.FullName,
                CompanyName: insert.CompanyName,
                CompanyTaxId: insert.CompanyTaxId,
                Department: insert.Department,
                Email: insert.Email,
                Telephone: insert.Telephone,
                PreferredLanguage: insert.PreferredLanguage,
                SecretQuestion: insert.SecretQuestion,
                SecretAnswerSalt: insert.SecretAnswerSalt,
                SecretAnswerHash: insert.SecretAnswerHash,
                SecretAnswerIterations: insert.SecretAnswerIterations);
            _byEmail.Add(insert.Email, record);
            return record;
        }
    }
}
