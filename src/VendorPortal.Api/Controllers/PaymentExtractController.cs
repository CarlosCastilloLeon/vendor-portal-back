using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Primitives;
using VendorPortal.Api.Models;
using VendorPortal.Api.Services;

namespace VendorPortal.Api.Controllers;

/// <summary>
/// Payment Extract: catálogo de filiales y búsqueda con los filtros y
/// ordenamientos de la interfaz web. Ambos endpoints exigen JWT.
/// Contrato: docs/api/payment-extract-api.md del frontend.
/// </summary>
[ApiController]
[Authorize]
public sealed class PaymentExtractController(PaymentExtractService service) : ControllerBase
{
    private static readonly string[] AllowedStatuses = ["Pending", "Cleared", "Paid", "Error"];
    private static readonly string[] AllowedDateFields = ["payment", "due", "issue"];
    private static readonly string[] AllowedSortFields =
        ["branch", "reference", "payment", "value", "amount", "status"];

    /// <summary>Catálogo para el dropdown Branch.</summary>
    [HttpGet("api/branches")]
    [ProducesResponseType<IReadOnlyList<BranchDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status401Unauthorized)]
    public IActionResult Branches() => Ok(service.GetBranches());

    /// <summary>
    /// Búsqueda paginada del extracto. Parámetros: branch, reference,
    /// status (repetible), dateField, from, to, page, size, sort=campo,dirección.
    /// </summary>
    [HttpGet("api/payment-extracts")]
    [ProducesResponseType<PageResponse<PaymentExtractItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status401Unauthorized)]
    public IActionResult Search()
    {
        var q = Request.Query;
        var fields = new List<string>();

        var branch = Single(q, "branch");
        var reference = Single(q, "reference");

        var statuses = new List<string>();
        foreach (var raw in Values(q, "status"))
        {
            var match = AllowedStatuses.FirstOrDefault(
                s => string.Equals(s, raw, StringComparison.OrdinalIgnoreCase));
            if (match is null) fields.Add("status");
            else if (!statuses.Contains(match)) statuses.Add(match);
        }

        var dateField = (Single(q, "dateField") ?? "payment").ToLowerInvariant();
        if (!AllowedDateFields.Contains(dateField)) fields.Add("dateField");

        var from = ParseDate(Single(q, "from"), "from", fields);
        var to = ParseDate(Single(q, "to"), "to", fields);
        if (from is not null && to is not null && from > to)
        {
            fields.Add("from");
            fields.Add("to");
        }

        var page = ParseInt(Single(q, "page"), 0, "page", fields);
        if (page < 0) fields.Add("page");
        var size = ParseInt(Single(q, "size"), 5, "size", fields);
        if (size < 1 || size > 100) fields.Add("size");

        var (sortField, sortDescending) = ParseSort(Single(q, "sort") ?? "payment,desc", fields);

        if (fields.Count > 0)
        {
            return BadRequest(new ApiErrorResponse(
                StatusCodes.Status400BadRequest,
                new ApiErrorDetail(
                    "VALIDATION_ERROR",
                    "Parámetros de búsqueda inválidos.",
                    fields.Distinct().ToArray())));
        }

        var result = service.Search(new PaymentExtractQuery(
            string.IsNullOrWhiteSpace(branch) ? null : branch.Trim(),
            string.IsNullOrWhiteSpace(reference) ? null : reference.Trim(),
            statuses,
            dateField,
            from,
            to,
            page,
            size,
            sortField,
            sortDescending));
        return Ok(result);
    }

    private static string? Single(IQueryCollection query, string name) =>
        query.TryGetValue(name, out var values) && values.Count > 0 ? values[0] : null;

    private static IEnumerable<string> Values(IQueryCollection query, string name)
    {
        if (!query.TryGetValue(name, out StringValues values)) yield break;
        foreach (var value in values)
        {
            // Acepta repetible (?status=Pending&status=Cleared) y separado por comas.
            foreach (var part in (value ?? string.Empty).Split(
                         ',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                yield return part;
            }
        }
    }

    private static DateOnly? ParseDate(string? raw, string field, List<string> fields)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        if (DateOnly.TryParseExact(raw.Trim(), "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return date;
        }
        fields.Add(field);
        return null;
    }

    private static int ParseInt(string? raw, int fallback, string field, List<string> fields)
    {
        if (string.IsNullOrWhiteSpace(raw)) return fallback;
        if (int.TryParse(raw.Trim(), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out var value))
        {
            return value;
        }
        fields.Add(field);
        return fallback;
    }

    private static (string Field, bool Descending) ParseSort(string raw, List<string> fields)
    {
        var parts = raw.Split(',', StringSplitOptions.TrimEntries);
        var field = parts.Length > 0 ? parts[0].ToLowerInvariant() : string.Empty;
        var direction = parts.Length > 1 ? parts[1].ToLowerInvariant() : "asc";
        if (parts.Length > 2 || !AllowedSortFields.Contains(field)) fields.Add("sort");
        if (direction is not ("asc" or "desc")) fields.Add("sort");
        return (AllowedSortFields.Contains(field) ? field : "payment", direction != "asc");
    }
}
