using System.Globalization;
using System.Text;
using VendorPortal.Api.Models;
using VendorPortal.Api.Repositories;

namespace VendorPortal.Api.Services;

/// <summary>
/// Búsqueda del extracto con los filtros y ordenamientos de la interfaz web:
/// branch, reference parcial sin mayúsculas/acentos, status repetible,
/// dateField (payment/due/issue) con rango from/to, paginación y sort.
/// </summary>
public sealed class PaymentExtractService(IPaymentExtractRepository repository)
{
    public IReadOnlyList<BranchDto> GetBranches() => repository.GetBranches();

    public PageResponse<PaymentExtractItemDto> Search(PaymentExtractQuery query)
    {
        var reference = Normalize(query.Reference ?? string.Empty);

        IEnumerable<PaymentRecord> filtered = repository.GetPayments().Where(p =>
            (string.IsNullOrEmpty(query.Branch) || p.Branch == query.Branch) &&
            (reference.Length == 0 || Normalize(p.Reference).Contains(reference)) &&
            (query.Statuses.Count == 0 || query.Statuses.Contains(p.Status)) &&
            (query.From is null || DateOf(p, query.DateField) >= query.From.Value) &&
            (query.To is null || DateOf(p, query.DateField) <= query.To.Value));

        var sorted = Sort(filtered, query.SortField, query.SortDescending).ToList();
        var total = sorted.Count;
        var content = sorted
            .Skip(query.Page * query.Size)
            .Take(query.Size)
            .Select(ToDto)
            .ToList();

        return new PageResponse<PaymentExtractItemDto>(
            content,
            total,
            total == 0 ? 0 : (int)Math.Ceiling(total / (double)query.Size),
            query.Page,
            query.Size);
    }

    private static IEnumerable<PaymentRecord> Sort(
        IEnumerable<PaymentRecord> items, string field, bool descending)
    {
        // Desempate estable por referencia, igual que una consulta SQL con ORDER BY secundario.
        IOrderedEnumerable<PaymentRecord> ordered = field switch
        {
            "branch" => Order(items, p => p.Branch, descending),
            "reference" => Order(items, p => p.Reference, descending),
            "value" or "amount" => Order(items, p => p.Value, descending),
            "status" => Order(items, p => p.Status, descending),
            _ => Order(items, p => p.Payment, descending), // payment
        };
        return ordered.ThenBy(p => p.Reference, StringComparer.Ordinal);
    }

    private static IOrderedEnumerable<PaymentRecord> Order<TKey>(
        IEnumerable<PaymentRecord> items, Func<PaymentRecord, TKey> key, bool descending) =>
        descending ? items.OrderByDescending(key) : items.OrderBy(key);

    private static DateOnly DateOf(PaymentRecord p, string dateField) => dateField switch
    {
        "due" => p.Due,
        "issue" => p.Issue,
        _ => p.Payment,
    };

    private static PaymentExtractItemDto ToDto(PaymentRecord p) => new(
        p.Branch,
        p.Reference,
        Format(p.Issue),
        Format(p.Posted),
        Format(p.Due),
        Format(p.Payment),
        p.Value.ToString("#,##0.00", CultureInfo.InvariantCulture),
        p.Type,
        p.Text,
        p.Status);

    private static string Format(DateOnly date) =>
        date.ToString("dd/MM/yy", CultureInfo.InvariantCulture);

    private static string Normalize(string value)
    {
        var decomposed = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(ch);
            }
        }
        return builder.ToString();
    }
}
