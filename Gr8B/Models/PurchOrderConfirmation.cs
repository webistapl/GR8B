namespace Gr8B.Models;

/// <summary>
/// Dziennik potwierdzenia zamówienia zakupu (TSK-044): migawka warunków z chwili potwierdzenia, tylko do dopisywania.
/// Późniejsza zmiana warunków i ponowne potwierdzenie dodają nową wersję; poprzednie wpisy pozostają niezmienione.
/// </summary>
public partial class PurchOrderConfirmation
{
    public long RecId { get; set; }
    public string DataAreaId { get; set; } = null!;
    public long PurchOrderRecId { get; set; }
    public int VersionNo { get; set; }
    public Guid RequestKey { get; set; }
    public DateOnly ConfirmationDate { get; set; }
    public DateTime ConfirmedDateTime { get; set; }
    public long ConfirmedByEmployeeId { get; set; }
    public string ConfirmedByAccount { get; set; } = null!;
    public long VendId { get; set; }
    public long ProjectRecId { get; set; }
    public long CurrencyCode { get; set; }
    public decimal TotalAmount { get; set; }
    public string PurchOrderNumber { get; set; } = null!;
    public string? Notes { get; set; }

    public virtual ICollection<PurchOrderConfirmationLine> Lines { get; set; } = new List<PurchOrderConfirmationLine>();
}

public partial class PurchOrderConfirmationLine
{
    public long RecId { get; set; }
    public long ConfirmationRecId { get; set; }
    public long PurchOrderLineRecId { get; set; }
    public int LineNumber { get; set; }
    public long ItemId { get; set; }
    public string ItemCode { get; set; } = null!;
    public string ItemName { get; set; } = null!;
    public long UnitId { get; set; }
    public string UnitCode { get; set; } = null!;
    public decimal Qty { get; set; }
    public decimal Price { get; set; }
    public decimal DiscountPercentage { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }

    /// <summary>Zapotrzebowanie źródłowe (pozycja zamówienia sprzedaży), jeśli wskazano.</summary>
    public long? SourceSalesOrderLineRecId { get; set; }

    public virtual PurchOrderConfirmation Confirmation { get; set; } = null!;
}

/// <summary>Dziennik zmian zamówienia zakupu po potwierdzeniu: ponowne otwarcie warunków i anulowanie niewykonanej części.</summary>
public partial class PurchOrderChange
{
    public long RecId { get; set; }
    public long PurchOrderRecId { get; set; }

    /// <summary>Reopen, CancelRemainder albo CancelDraft.</summary>
    public string Action { get; set; } = null!;
    public long? PurchOrderLineRecId { get; set; }
    public decimal? Qty { get; set; }
    public string Reason { get; set; } = null!;
    public DateTime ChangedDateTime { get; set; }
    public long ChangedByEmployeeId { get; set; }
    public string ChangedByAccount { get; set; } = null!;
}
