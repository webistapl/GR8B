using Gr8B.Companies;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Gr8B.Engine;

/// <summary>
/// Trwała zgodność faktury roboczej z jej źródłami (TSK-011, decyzja review #183): klient faktury jest klientem zamówienia,
/// projekt faktury jest projektem zamówienia (także brak projektu), a projekt przypisany do klienta należy do klienta faktury.
/// Regułę egzekwuje baza (migracja InvoiceSourceConsistency): złożone FK do zamówienia oraz wyzwalacze dla części
/// z opcjonalnym projektem i klientem projektu, z blokadą wiersza źródła przeciw równoległym zmianom. Aplikacja sprawdza
/// to samo przed zapisem, a odmowę bazy zamienia na komunikat.
/// </summary>
public static class InvoiceSourceIntegrity
{
    public const string OrderCustomerConstraint = "FK_SalesInvoiceTable_OrderCustomer";
    public const string OrderProjectConstraint = "FK_SalesInvoiceTable_OrderProject";
    public const string OrderProjectCheck = "CK_SalesInvoiceTable_OrderProject";
    public const string ProjectCustomerCheck = "CK_SalesInvoiceTable_ProjectCustomer";

    private static readonly HashSet<string> Constraints = new(StringComparer.Ordinal)
    {
        OrderCustomerConstraint, OrderProjectConstraint, OrderProjectCheck, ProjectCustomerCheck
    };

    /// <summary>Odmowa bazy z powodu niezgodności faktury i jej źródeł (FK albo wyzwalacz).</summary>
    public static bool IsViolation(Exception ex) =>
        (ex as DbUpdateException)?.InnerException is PostgresException { SqlState: "23503" or "23514" } pg
        && pg.ConstraintName != null && Constraints.Contains(pg.ConstraintName);

    public const string ChangedSourceMessage =
        "Klient, projekt lub zamówienie zmieniły się w międzyczasie i nie są już ze sobą zgodne. Odśwież stronę i sprawdź dane.";

    /// <summary>Błąd, jeżeli zmiana klienta lub projektu zamówienia rozspójniłaby faktury robocze tego zamówienia.</summary>
    public static async Task<string?> OrderChangeErrorAsync(AppDbContext db, string dataAreaId, long orderId, long? custId, long? projectId, CancellationToken ct = default)
    {
        var invoices = await db.SalesInvoiceTables.AsNoTracking().InCompany(dataAreaId)
            .Where(i => i.SalesOrderId == orderId && (i.CustId != custId || i.ProjectId != projectId))
            .Select(i => i.InvoiceId).ToListAsync(ct);
        return invoices.Count == 0 ? null
            : $"Zamówienie ma faktury robocze ({string.Join(", ", invoices)}) z innym klientem lub projektem; nie można ich rozspójnić. Zmień najpierw faktury.";
    }

    /// <summary>Błąd, jeżeli przypisanie klienta projektu rozspójniłoby faktury robocze tego projektu.</summary>
    public static async Task<string?> ProjectCustomerChangeErrorAsync(AppDbContext db, string dataAreaId, long projectId, long? custId, CancellationToken ct = default)
    {
        if (custId == null) return null;
        var invoices = await db.SalesInvoiceTables.AsNoTracking().InCompany(dataAreaId)
            .Where(i => i.ProjectId == projectId && i.CustId != custId)
            .Select(i => i.InvoiceId).ToListAsync(ct);
        return invoices.Count == 0 ? null
            : $"Projekt ma faktury robocze ({string.Join(", ", invoices)}) innego klienta; zmiana klienta projektu je rozspójni.";
    }
}
