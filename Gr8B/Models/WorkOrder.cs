namespace Gr8B.Models;

public static class WorkOrderStatuses
{
    public const string Draft = "Draft";
    public const string Released = "Released";
    public const string OnHold = "OnHold";
    public const string Closed = "Closed";
    public const string Cancelled = "Cancelled";
}

/// <summary>
/// Zlecenie pracy projektu (OP-11, US-026): plan i polecenie wykonania zadania, także samodzielnego (bez zlecenia produkcji).
/// Opcjonalnie wiąże się z pozycją sprzedaży albo z operacją zlecenia produkcyjnego tego samego projektu i spółki (jedno źródło). Karta wykonania (US-027) jest osobnym dokumentem;
/// zlecenie nie jest dostawą ani wykonaniem sprzedaży klientowi.
/// </summary>
public partial class WorkOrder
{
    public long RecId { get; set; }
    public string DataAreaId { get; set; } = null!;
    public string WorkOrderNo { get; set; } = null!;
    public Guid RequestKey { get; set; }
    public long ProjectRecId { get; set; }
    public string Name { get; set; } = null!;
    public string Scope { get; set; } = null!;

    /// <summary>Opcjonalna pozycja sprzedaży (zamówienie tego samego projektu i spółki).</summary>
    public long? SalesOrderLineRecId { get; set; }

    /// <summary>
    /// Opcjonalna operacja zlecenia produkcyjnego (OP11-B), razem ze zleceniem: baza wymusza tę samą spółkę i projekt.
    /// Praca kart takiego zlecenia jest pracą tej operacji (liczona raz), a nie drugim, niezależnym wykonaniem projektu.
    /// </summary>
    public long? ProductionOrderRecId { get; set; }
    public long? ProductionOperationRecId { get; set; }
    public long ResponsibleEmployeeId { get; set; }
    public DateOnly PlannedStart { get; set; }
    public DateOnly PlannedEnd { get; set; }

    /// <summary>Plan czasu w godzinach; jawny czas, bez rejestratora (P08).</summary>
    public decimal? PlannedHours { get; set; }
    public string Status { get; set; } = WorkOrderStatuses.Draft;
    public string? StatusReason { get; set; }
    public DateTime CreatedDateTime { get; set; }
    public long CreatedByEmployeeId { get; set; }
    public string CreatedByAccount { get; set; } = null!;
    public uint Version { get; set; }
}

/// <summary>Dziennik zmian stanu zlecenia pracy; tylko do dopisywania.</summary>
public partial class WorkOrderStatusChange
{
    public long RecId { get; set; }
    public long WorkOrderRecId { get; set; }

    /// <summary>Create, Release, Hold, Resume, Cancel albo Close.</summary>
    public string Action { get; set; } = null!;
    public string? FromStatus { get; set; }
    public string ToStatus { get; set; } = null!;
    public string? Reason { get; set; }
    public DateTime ChangedDateTime { get; set; }
    public long ChangedByEmployeeId { get; set; }
    public string ChangedByAccount { get; set; } = null!;
}
