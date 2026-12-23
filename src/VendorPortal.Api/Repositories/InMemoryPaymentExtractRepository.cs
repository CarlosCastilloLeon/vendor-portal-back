using VendorPortal.Api.Models;

namespace VendorPortal.Api.Repositories;

/// <summary>
/// Datos semilla en memoria, equivalentes a los del mock del frontend
/// (6 filiales y 13 registros). Sin datos reales de proveedores.
/// </summary>
public sealed class InMemoryPaymentExtractRepository : IPaymentExtractRepository
{
    private static readonly BranchDto[] Branches =
    [
        new("10001", "São Paulo", "São Paulo", "SP"),
        new("20002", "Curitiba", "Curitiba", "PR"),
        new("28644", "Sorocaba", "Sorocaba", "SP"),
        new("30003", "Belo Horizonte", "Belo Horizonte", "MG"),
        new("40004", "Porto Alegre", "Porto Alegre", "RS"),
        new("50005", "Recife", "Recife", "PE"),
    ];

    private static readonly PaymentRecord[] Payments =
    [
        new("28644", "000541403-5", D(2026,7,10), D(2026,7,12), D(2026,7,20), D(2026,7,20), -27475.85m, "RE", "DEMO ; 5201AA ; 000541403-5", "Cleared"),
        new("28644", "000541404-1", D(2026,7,11), D(2026,7,13), D(2026,8,2),  D(2026,8,2),  -12300.00m, "RE", "DEMO ; 5201AA ; 000541404-1", "Pending"),
        new("10001", "000541405-9", D(2026,7,5),  D(2026,7,6),  D(2026,7,15), D(2026,7,15), -5980.40m,  "RE", "DEMO ; 5201AA ; 000541405-9", "Paid"),
        new("10001", "000541406-2", D(2026,7,1),  D(2026,7,2),  D(2026,7,10), D(2026,7,10), -1250.00m,  "RE", "DEMO ; erro de exemplo", "Error"),
        new("20002", "000541407-0", D(2026,7,15), D(2026,7,16), D(2026,8,2),  D(2026,8,2),  -8400.00m,  "RE", "DEMO ; 5201AA ; 000541407-0", "Pending"),
        new("20002", "000541408-8", D(2026,6,18), D(2026,6,19), D(2026,7,2),  D(2026,7,2),  -3100.50m,  "RE", "DEMO ; 5201AA ; 000541408-8", "Paid"),
        new("28644", "000541409-6", D(2026,6,20), D(2026,6,21), D(2026,7,15), D(2026,7,15), -19900.00m, "RE", "DEMO ; 5201AA ; 000541409-6", "Cleared"),
        new("30003", "000541410-0", D(2026,7,8),  D(2026,7,9),  D(2026,7,15), D(2026,7,15), -4720.10m,  "RE", "DEMO ; 5201AA ; 000541410-0", "Paid"),
        new("30003", "000541411-8", D(2026,7,14), D(2026,7,15), D(2026,8,2),  D(2026,8,2),  -9150.00m,  "RE", "DEMO ; 5201AA ; 000541411-8", "Pending"),
        new("40004", "000541412-6", D(2026,7,3),  D(2026,7,4),  D(2026,7,15), D(2026,7,15), -6330.75m,  "RE", "DEMO ; 5201AA ; 000541412-6", "Cleared"),
        new("40004", "000541413-4", D(2026,6,22), D(2026,6,23), D(2026,7,2),  D(2026,7,2),  -2480.00m,  "RE", "DEMO ; erro de exemplo", "Error"),
        new("50005", "000541414-2", D(2026,7,9),  D(2026,7,10), D(2026,7,20), D(2026,7,20), -11905.60m, "RE", "DEMO ; 5201AA ; 000541414-2", "Paid"),
        new("50005", "000541415-0", D(2026,7,16), D(2026,7,17), D(2026,8,2),  D(2026,8,2),  -7640.25m,  "RE", "DEMO ; 5201AA ; 000541415-0", "Pending"),
    ];

    public IReadOnlyList<BranchDto> GetBranches() => Branches;

    public IReadOnlyList<PaymentRecord> GetPayments() => Payments;

    private static DateOnly D(int year, int month, int day) => new(year, month, day);
}
