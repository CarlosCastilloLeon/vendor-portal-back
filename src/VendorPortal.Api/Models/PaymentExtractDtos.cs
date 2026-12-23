namespace VendorPortal.Api.Models;

/// <summary>Filial del catálogo del dropdown Branch (GET /api/branches).</summary>
public sealed record BranchDto(string Code, string Name, string City, string State);

/// <summary>
/// Registro del extracto tal como lo espera la interfaz web
/// (contrato docs/api/payment-extract-api.md del frontend):
/// fechas dd/MM/yy y valor con formato, igual que la simulación.
/// </summary>
public sealed record PaymentExtractItemDto(
    string Branch,
    string Reference,
    string Issue,
    string Posted,
    string Due,
    string Payment,
    string Value,
    string Type,
    string Text,
    string Status);

/// <summary>Respuesta página de GET /api/payment-extracts.</summary>
public sealed record PageResponse<T>(
    IReadOnlyList<T> Content,
    int TotalElements,
    int TotalPages,
    int Page,
    int Size);

/// <summary>Filtros y ordenamiento de la búsqueda, ya validados.</summary>
public sealed record PaymentExtractQuery(
    string? Branch,
    string? Reference,
    IReadOnlyList<string> Statuses,
    string DateField,
    DateOnly? From,
    DateOnly? To,
    int Page,
    int Size,
    string SortField,
    bool SortDescending);
