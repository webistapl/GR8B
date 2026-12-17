using Gr8B.Infrastructure.Attributes;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gr8B.Models;

/// <summary>Kody statusów zamówienia zakupu (kolumna <c>PurchOrderStatus</c>); stabilne, nie zależą od RecId słownika.</summary>
public static class PurchaseStatuses
{
    public const int Draft = 0;
    public const int Confirmed = 1;
    public const int Revision = 2;
    public const int Cancelled = 3;

    public static string Label(int status) => status switch
    {
        Draft => "Robocze", Confirmed => "Potwierdzone", Revision => "Zmiana warunków", Cancelled => "Anulowane", _ => "Nieznany"
    };
}

/// <summary>
/// Zamówienie zakupu projektu (US-022): jeden dostawca, jeden projekt i jedna waluta w nagłówku. Dostawca i projekt są
/// jawnymi relacjami (projekt w tej samej spółce); pozycje wskazują kartotekę, jednostkę i opcjonalnie zapotrzebowanie
/// (pozycję zamówienia sprzedaży tego projektu). Zakup nie księguje faktury i nie zmienia ilości rozliczalnej sprzedaży.
/// </summary>
public partial class PurchOrder : Gr8B.Companies.ICompanyOwned
{
    public string DataAreaId { get; set; } = null!;

    /// <summary>Klucz idempotencji formularza tworzenia.</summary>
    public Guid RequestKey { get; set; }
    public long? CurrencyCode { get; set; }
    public long CreatedByEmployeeId { get; set; }
    public string CreatedByAccount { get; set; } = null!;

    /// <summary>Token współbieżności (xmin PostgreSQL).</summary>
    public uint Version { get; set; }

    public virtual ICollection<PurchOrderLine> Lines { get; set; } = new List<PurchOrderLine>();

    [EntityAppField]
    [NotMapped]
    public string? AppNote { get; set; }
}
