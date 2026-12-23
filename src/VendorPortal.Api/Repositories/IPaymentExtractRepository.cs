using VendorPortal.Api.Models;

namespace VendorPortal.Api.Repositories;

/// <summary>Registro interno del extracto, con tipos reales para filtrar y ordenar.</summary>
public sealed record PaymentRecord(
    string Branch,
    string Reference,
    DateOnly Issue,
    DateOnly Posted,
    DateOnly Due,
    DateOnly Payment,
    decimal Value,
    string Type,
    string Text,
    string Status);

/// <summary>
/// Fuente de datos de Payment Extract. Hoy es en memoria con datos semilla;
/// mañana se cambia por base de datos sin tocar controlador ni servicio.
/// </summary>
public interface IPaymentExtractRepository
{
    IReadOnlyList<BranchDto> GetBranches();
    IReadOnlyList<PaymentRecord> GetPayments();
}
