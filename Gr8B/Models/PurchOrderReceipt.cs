namespace Gr8B.Models;

/// <summary>
/// Dziennik przyjęć zakupu (TSK-045): przyjęcie części pozycji zamówienia zakupu do projektu. Wpis jest tylko dopisywany;
/// błąd koryguje się odwróceniem (<see cref="PurchOrderReceiptReversal"/>), nie edycją. Przyjęcie nie jest wykonaniem sprzedaży:
/// nie zmienia ilości rozliczalnej klienta i nie tworzy dokumentu rozliczeniowego.
/// </summary>
public partial class PurchOrderReceipt
{
    public long RecId { get; set; }
    public string DataAreaId { get; set; } = null!;
    public long PurchOrderRecId { get; set; }
    public long PurchOrderLineRecId { get; set; }
    public decimal Qty { get; set; }
    public DateOnly ReceiptDate { get; set; }
    public Guid RequestKey { get; set; }
    public string? DocumentRef { get; set; }
    public string? Notes { get; set; }
    public DateTime ReceivedDateTime { get; set; }
    public long ReceivedByEmployeeId { get; set; }
    public string ReceivedByAccount { get; set; } = null!;
}

/// <summary>Odwrócenie przyjęcia: jedno na przyjęcie, z powodem i autorem; przyjęcie pozostaje w dzienniku.</summary>
public partial class PurchOrderReceiptReversal
{
    public long RecId { get; set; }
    public string DataAreaId { get; set; } = null!;
    public long ReceiptRecId { get; set; }
    public string Reason { get; set; } = null!;
    public DateTime ReversedDateTime { get; set; }
    public long ReversedByEmployeeId { get; set; }
    public string ReversedByAccount { get; set; } = null!;
}
