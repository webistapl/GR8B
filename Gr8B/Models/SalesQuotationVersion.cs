namespace Gr8B.Models;

/// <summary>
/// Wydana wersja oferty (TSK-020, AC06). Tylko do dopisywania: warunki, pozycje, kwoty, waluta i wersja profilu są migawką
/// z chwili wydania i nie zmieniają się po edycji kartotek ani po otwarciu kolejnej wersji roboczej. Jedyną późniejszą
/// zmianą jest jednokrotne odnotowanie przekazania klientowi (kanał i data), które nie dotyka treści.
/// </summary>
public partial class SalesQuotationVersion : Gr8B.Companies.ICompanyOwned
{
    public long RecId { get; set; }
    public string DataAreaId { get; set; } = null!;
    public long QuotationRecId { get; set; }

    /// <summary>Numer wersji w obrębie oferty, od 1.</summary>
    public int VersionNo { get; set; }

    /// <summary>Klucz idempotencji formularza wydania: ponowienie tej samej operacji zwraca ten wpis.</summary>
    public Guid RequestKey { get; set; }

    public DateTime ReleasedDateTime { get; set; }
    public long ReleasedByEmployeeId { get; set; }
    public string ReleasedByAccount { get; set; } = null!;

    /// <summary>Wersja profilu kalkulacji, na której wydano treść (P06/US-032).</summary>
    public string ProfileVersion { get; set; } = null!;

    public string QuotationNumber { get; set; } = null!;
    public DateOnly QuotationDate { get; set; }
    public DateOnly ValidUntilDate { get; set; }
    public long CustId { get; set; }
    public string CustAlias { get; set; } = null!;
    public string CustName { get; set; } = null!;
    public long CurrencyRecId { get; set; }
    public string CurrencyCode { get; set; } = null!;
    public long? PaymentTermsId { get; set; }
    public string? PaymentTermsName { get; set; }
    public long? DeliveryTermsId { get; set; }
    public string? DeliveryTermsName { get; set; }
    public long? ProjectRecId { get; set; }
    public string? Notes { get; set; }
    public decimal TotalAmount { get; set; }

    /// <summary>Odnotowanie przekazania (spec. 04 §6): data biznesowa i kanał, osobno od wydania; nie dowodzi wysłania e-maila.</summary>
    public DateOnly? HandoverDate { get; set; }
    public string? HandoverChannel { get; set; }
    public DateTime? HandoverRecordedDateTime { get; set; }
    public long? HandoverRecordedByEmployeeId { get; set; }
    public string? HandoverRecordedByAccount { get; set; }

    public virtual ICollection<SalesQuotationVersionLine> Lines { get; set; } = new List<SalesQuotationVersionLine>();
}

/// <summary>Pozycja wydanej wersji oferty: kod i nazwa towaru, jednostka oraz kwoty utrwalone w chwili wydania.</summary>
public partial class SalesQuotationVersionLine
{
    public long RecId { get; set; }
    public long VersionRecId { get; set; }

    /// <summary>Pozycja szkicu, z której powstała migawka (informacyjnie; szkic następnej wersji może ją zmienić).</summary>
    public long QuotationLineRecId { get; set; }
    public int LineNum { get; set; }
    public long ItemId { get; set; }
    public string ItemCode { get; set; } = null!;
    public string ItemName { get; set; } = null!;
    public string Description { get; set; } = null!;
    public long UnitId { get; set; }
    public string UnitCode { get; set; } = null!;
    public decimal Qty { get; set; }
    public decimal SalesPrice { get; set; }
    public decimal DiscountPercent { get; set; }
    /// <summary>Rabat kwotowy całej pozycji, stosowany po procentowym (D15).</summary>
    public decimal DiscountAmount { get; set; }
    public decimal LineAmount { get; set; }
    public DateOnly? RequestedDate { get; set; }

    public virtual SalesQuotationVersion Version { get; set; } = null!;
}

/// <summary>
/// Dziennik operacji oferty (TSK-020): Release, NewRevision, Handover. Tylko do dopisywania, z wykonawcą i czasem.
/// </summary>
public partial class SalesQuotationStatusChange : Gr8B.Companies.ICompanyOwned
{
    public long RecId { get; set; }
    public string DataAreaId { get; set; } = null!;
    public long QuotationRecId { get; set; }
    public string Action { get; set; } = null!;
    public int VersionNo { get; set; }
    public long FromStatus { get; set; }
    public long ToStatus { get; set; }
    public string? Reason { get; set; }
    public string ActorAccount { get; set; } = null!;
    public long ActorEmployeeId { get; set; }
    public DateTime ChangedDateTime { get; set; }
}
