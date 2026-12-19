namespace Gr8B.Models;

/// <summary>
/// Dokument roboczy rozliczenia (OP-06, TSK-033): przygotowanie danych do dalszego wystawienia w Optimie dla jednego
/// zamówienia, jednego klienta, projektu, spółki i waluty. Nie jest fakturą ani potwierdzeniem jej wystawienia i nie zajmuje
/// ilości — zajęcie następuje dopiero przy zatwierdzeniu (TSK-035). Kwoty są wstępne, wg profilu kalkulacji (P06).
/// </summary>
public partial class SettlementDraft
{
    public long RecId { get; set; }
    public string DataAreaId { get; set; } = null!;

    /// <summary>Numer dokumentu roboczego nadany przez serwer z numeracji spółki.</summary>
    public string DraftNumber { get; set; } = null!;
    public long SalesOrderRecId { get; set; }
    public long ProjectRecId { get; set; }
    public long CustId { get; set; }
    public long CurrencyCode { get; set; }

    /// <summary>Wersja potwierdzenia zamówienia, z której pochodzą warunki handlowe.</summary>
    public int ConfirmationVersionNo { get; set; }

    /// <summary>Klucz idempotencji formularza w obrębie zamówienia.</summary>
    public Guid RequestKey { get; set; }

    /// <summary>Draft albo Cancelled (anulowanie szkicu to odrębna operacja od anulowania zatwierdzonego dokumentu).</summary>
    public string Status { get; set; } = SettlementDraftStatuses.Draft;

    /// <summary>Proponowana data dokumentu (data biznesowa).</summary>
    public DateOnly ProposedDate { get; set; }
    public string? Notes { get; set; }
    public decimal NetAmount { get; set; }
    public DateTime CreatedDateTime { get; set; }
    public long CreatedByEmployeeId { get; set; }
    public string CreatedByAccount { get; set; } = null!;
    public uint Version { get; set; }

    public virtual ICollection<SettlementDraftLine> Lines { get; set; } = new List<SettlementDraftLine>();
}

public static class SettlementDraftStatuses
{
    public const string Draft = "Draft";
    public const string Cancelled = "Cancelled";
}

public partial class SettlementDraftLine
{
    public long RecId { get; set; }
    public long DraftRecId { get; set; }

    /// <summary>Zamówienie szkicu powtórzone na pozycji: złożone FK wiążą pozycję, pozycję zamówienia i realizację z tym samym zamówieniem (TSK-034).</summary>
    public long SalesOrderRecId { get; set; }
    public long SalesOrderLineRecId { get; set; }

    /// <summary>Wpis dziennika realizacji, z którego pochodzi ilość.</summary>
    public long FulfillmentLineRecId { get; set; }
    public decimal Qty { get; set; }

    /// <summary>Warunki z potwierdzenia zamówienia (migawka w momencie tworzenia szkicu).</summary>
    public decimal SalesPrice { get; set; }
    public decimal DiscountPercentage { get; set; }
    public decimal NetAmount { get; set; }

    public virtual SettlementDraft Draft { get; set; } = null!;
}
