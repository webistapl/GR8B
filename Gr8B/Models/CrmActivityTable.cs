using System;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

/// <summary>Stabilne kody statusu aktywności CRM (TSK-018). Zakończona i anulowana są stanami końcowymi.</summary>
public static class ActivityStatus
{
    public const string Planned = "Planned";
    public const string InProgress = "InProgress";
    public const string Done = "Done";
    public const string Cancelled = "Cancelled";

    public static readonly string[] All = { Planned, InProgress, Done, Cancelled };

    public static bool IsOpen(string status) => status is Planned or InProgress;

    public static string Label(string status) => status switch
    {
        Planned => "Planowana",
        InProgress => "W toku",
        Done => "Zakończona",
        Cancelled => "Anulowana",
        _ => status
    };
}

public partial class CrmActivityTable
{
    [Key]
    public long RecId { get; set; }

    public long CustId { get; set; }

    public long ActivityTypeId { get; set; }

    public string? Subject { get; set; }

    public string? Description { get; set; }

    /// <summary>Termin aktywności (data biznesowa).</summary>
    public DateTime ActivityDate { get; set; }

    /// <summary>Odpowiedzialny pracownik; obowiązkowy.</summary>
    public long? OwnerId { get; set; }

    public long? ContactPersonRecId { get; set; }

    /// <summary>Szansa sprzedaży tej samej spółki i tego samego klienta (opcjonalna).</summary>
    public long? OpportunityId { get; set; }

    /// <summary>Stabilny kod statusu (<see cref="ActivityStatus"/>).</summary>
    public string Status { get; set; } = ActivityStatus.Planned;

    /// <summary>Data zakończenia lub anulowania (data biznesowa).</summary>
    public DateTime? ClosedDate { get; set; }

    public long? ClosedBy { get; set; }

    /// <summary>Powód anulowania (obowiązkowy) lub wynik zakończenia (opcjonalny).</summary>
    public string? CloseReason { get; set; }
}
