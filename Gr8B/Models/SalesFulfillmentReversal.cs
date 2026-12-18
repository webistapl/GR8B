namespace Gr8B.Models;

/// <summary>
/// Odwrócenie (korekta) wpisu dziennika realizacji (TSK-032). Utrwalony wpis nie jest edytowany ani usuwany; błędną lub
/// cofniętą ilość kompensuje osobny, dopisywany zapis z powodem i autorem.
/// </summary>
public partial class SalesFulfillmentReversal
{
    public long RecId { get; set; }
    public string DataAreaId { get; set; } = null!;
    public long SalesOrderRecId { get; set; }
    public long FulfillmentLineRecId { get; set; }

    /// <summary>Klucz idempotencji formularza w obrębie zamówienia.</summary>
    public Guid RequestKey { get; set; }

    /// <summary>Dodatnia, cofana część ilości wpisu.</summary>
    public decimal Qty { get; set; }
    public string Reason { get; set; } = null!;
    public DateTime ReversedDateTime { get; set; }
    public long ReversedByEmployeeId { get; set; }
    public string ReversedByAccount { get; set; } = null!;

    public virtual SalesFulfillmentLine FulfillmentLine { get; set; } = null!;
}
