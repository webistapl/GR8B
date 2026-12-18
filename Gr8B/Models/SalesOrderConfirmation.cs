namespace Gr8B.Models;

/// <summary>
/// Dziennik potwierdzenia zamówienia (OP-02). Tylko do dopisywania: treść (pozycje i warunki) jest migawką z chwili
/// potwierdzenia i nie zmienia się po edycji kartotek. Kolejne potwierdzenie zmienionych warunków (TSK-027) doda nową wersję.
/// </summary>
public partial class SalesOrderConfirmation
{
    public long RecId { get; set; }
    public string DataAreaId { get; set; } = null!;
    public long SalesOrderRecId { get; set; }

    /// <summary>Numer wersji potwierdzenia zamówienia, od 1.</summary>
    public int VersionNo { get; set; }

    /// <summary>Klucz idempotencji formularza: ponowienie tej samej operacji zwraca ten wpis.</summary>
    public Guid RequestKey { get; set; }

    /// <summary>Jawna data biznesowa potwierdzenia; osobno od czasu wykonania operacji.</summary>
    public DateOnly ConfirmationDate { get; set; }
    public DateTime ConfirmedDateTime { get; set; }
    public long ConfirmedByEmployeeId { get; set; }
    public string ConfirmedByAccount { get; set; } = null!;

    public long ProjectRecId { get; set; }
    public bool ProjectCreated { get; set; }
    public long CustId { get; set; }
    public long CurrencyCode { get; set; }
    public decimal TotalAmount { get; set; }
    public string SalesOrderNumber { get; set; } = null!;
    public string? Notes { get; set; }

    public virtual ICollection<SalesOrderConfirmationLine> Lines { get; set; } = new List<SalesOrderConfirmationLine>();
}

public partial class SalesOrderConfirmationLine
{
    public long RecId { get; set; }
    public long ConfirmationRecId { get; set; }
    public long SalesOrderLineRecId { get; set; }
    public int LineNumber { get; set; }
    public long ItemId { get; set; }
    public string ItemCode { get; set; } = null!;
    public string ItemName { get; set; } = null!;
    public long UnitId { get; set; }
    public string UnitCode { get; set; } = null!;
    public decimal Qty { get; set; }
    public decimal SalesPrice { get; set; }
    public decimal DiscountPercentage { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalLineAmount { get; set; }

    public virtual SalesOrderConfirmation Confirmation { get; set; } = null!;
}
