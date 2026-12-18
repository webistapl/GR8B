namespace Gr8B.Models;

/// <summary>
/// Dziennik zmian stanu zamówienia (TSK-027): stany zmieniają jawne akcje, nie edycja pola. Tylko do dopisywania.
/// Action: Confirm, Reconfirm, Reopen, RevertRevision.
/// </summary>
public partial class SalesOrderStatusChange
{
    public long RecId { get; set; }
    public string DataAreaId { get; set; } = null!;
    public long SalesOrderRecId { get; set; }
    public string Action { get; set; } = null!;
    public long FromStatus { get; set; }
    public long ToStatus { get; set; }
    public string? Reason { get; set; }
    public string ActorAccount { get; set; } = null!;
    public long ActorEmployeeId { get; set; }
    public DateTime ChangedDateTime { get; set; }
}

/// <summary>
/// Anulowanie niewykonanej reszty pozycji (OP-04) z powodem. Dziennik tylko do dopisywania; nie usuwa potwierdzeń
/// ani wykonania. <see cref="AcceptedQtyAtTime"/> to wykonanie znane w chwili anulowania.
/// </summary>
public partial class SalesOrderRemainderCancellation
{
    public long RecId { get; set; }
    public string DataAreaId { get; set; } = null!;
    public long SalesOrderRecId { get; set; }
    public long SalesOrderLineRecId { get; set; }
    public decimal Qty { get; set; }
    public decimal AcceptedQtyAtTime { get; set; }
    public string Reason { get; set; } = null!;
    public string ActorAccount { get; set; } = null!;
    public long ActorEmployeeId { get; set; }
    public DateTime CancelledDateTime { get; set; }
}
