namespace Gr8B.Models;

public static class ProductionStatuses
{
    public const string Created = "Created";
    public const string Planned = "Planned";
    public const string Released = "Released";
    public const string Started = "Started";
    public const string Completed = "Completed";
    public const string Closed = "Closed";
    public const string Cancelled = "Cancelled";

    public static string Label(string status) => status switch
    {
        Created => "Utworzone", Planned => "Zaplanowane", Released => "Zwolnione", Started => "Rozpoczęte", Completed => "Zgłoszone jako zakończone", Closed => "Zamknięte", Cancelled => "Anulowane", _ => status
    };
}

/// <summary>
/// Wzorzec prostej BOM i marszruty wyrobu (US-024). Wersja jest niezmienna: zmiana to nowa wersja. Ilości komponentów i godziny
/// operacji dotyczą <see cref="BaseQty"/> sztuk wyrobu. Wzorzec jest tylko źródłem kopiowania — zlecenie ma własny plan.
/// </summary>
public partial class ProductionTemplate : Gr8B.Companies.ICompanyOwned
{
    public long RecId { get; set; }
    public string DataAreaId { get; set; } = null!;
    public long ItemId { get; set; }
    public int VersionNo { get; set; }
    public string Name { get; set; } = null!;
    public decimal BaseQty { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedDateTime { get; set; }
    public string CreatedByAccount { get; set; } = null!;

    public virtual ICollection<ProductionTemplateOperation> Operations { get; set; } = new List<ProductionTemplateOperation>();
    public virtual ICollection<ProductionTemplateComponent> Components { get; set; } = new List<ProductionTemplateComponent>();
}

public partial class ProductionTemplateOperation
{
    public long RecId { get; set; }
    public long TemplateRecId { get; set; }
    public int OperationNo { get; set; }
    public string Name { get; set; } = null!;
    public decimal PlannedHours { get; set; }
}

public partial class ProductionTemplateComponent
{
    public long RecId { get; set; }
    public long TemplateRecId { get; set; }
    public int LineNo { get; set; }
    public long ItemId { get; set; }
    public long UnitId { get; set; }
    public decimal Qty { get; set; }
}

/// <summary>
/// Zlecenie produkcyjne projektu (OP-11, US-024): wyrób, ilość, jednostka (z kartoteki), opcjonalne źródło sprzedaży i własny
/// plan operacji oraz komponentów (kopia wzorca w chwili utworzenia). Samo zlecenie nie jest dostawą ani wykonaniem sprzedaży.
/// </summary>
public partial class ProductionOrder : Gr8B.Companies.ICompanyOwned
{
    public long RecId { get; set; }
    public string DataAreaId { get; set; } = null!;
    public string OrderNo { get; set; } = null!;
    public Guid RequestKey { get; set; }
    public long ProjectRecId { get; set; }
    public long? SalesOrderLineRecId { get; set; }
    public long ItemId { get; set; }
    public long UnitId { get; set; }
    public decimal Qty { get; set; }

    /// <summary>Wzorzec, z którego skopiowano plan (informacyjnie; plan nie zależy od wzorca).</summary>
    public long? TemplateRecId { get; set; }
    public DateOnly PlannedStart { get; set; }
    public DateOnly PlannedEnd { get; set; }
    public long ResponsibleEmployeeId { get; set; }
    public string Status { get; set; } = ProductionStatuses.Created;
    public string? StatusReason { get; set; }
    public DateTime CreatedDateTime { get; set; }
    public long CreatedByEmployeeId { get; set; }
    public string CreatedByAccount { get; set; } = null!;
    public uint Version { get; set; }

    public virtual ICollection<ProductionOrderOperation> Operations { get; set; } = new List<ProductionOrderOperation>();
    public virtual ICollection<ProductionOrderComponent> Components { get; set; } = new List<ProductionOrderComponent>();
}

public partial class ProductionOrderOperation
{
    public long RecId { get; set; }
    public long ProductionOrderRecId { get; set; }
    public int OperationNo { get; set; }
    public string Name { get; set; } = null!;
    public decimal PlannedHours { get; set; }
}

public partial class ProductionOrderComponent
{
    public long RecId { get; set; }
    public long ProductionOrderRecId { get; set; }
    public int LineNo { get; set; }
    public long ItemId { get; set; }
    public long UnitId { get; set; }
    public decimal QtyRequired { get; set; }
}

/// <summary>Dziennik zmian stanu zlecenia produkcyjnego; tylko do dopisywania.</summary>
public partial class ProductionOrderStatusChange
{
    public long RecId { get; set; }
    public long ProductionOrderRecId { get; set; }
    public string Action { get; set; } = null!;
    public string? FromStatus { get; set; }
    public string ToStatus { get; set; } = null!;
    public string? Reason { get; set; }
    public DateTime ChangedDateTime { get; set; }
    public long ChangedByEmployeeId { get; set; }
    public string ChangedByAccount { get; set; } = null!;
}

public static class ProductionReportStatuses
{
    public const string Reported = "Reported";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";

    public static string Label(string status) => status switch { Reported => "Zgłoszony", Approved => "Zatwierdzony", Rejected => "Odrzucony", _ => status };
}

/// <summary>
/// Dziennik wykonania operacji zlecenia produkcyjnego (US-025): czas jawnie podany przez zgłaszającego i znacznik zakończenia
/// operacji. Zakończenie operacji nie oznacza wykonania wyrobu. Wpis jest tylko dopisywany; błąd koryguje odwrócenie.
/// </summary>
public partial class ProductionOperationReport : Gr8B.Companies.ICompanyOwned
{
    public long RecId { get; set; }
    public string DataAreaId { get; set; } = null!;
    public long ProductionOrderRecId { get; set; }
    public long OperationRecId { get; set; }
    public DateOnly ReportDate { get; set; }
    public decimal Hours { get; set; }
    public bool IsFinal { get; set; }
    public string? Notes { get; set; }
    public Guid RequestKey { get; set; }
    public DateTime ReportedDateTime { get; set; }
    public long ReportedByEmployeeId { get; set; }
    public string ReportedByAccount { get; set; } = null!;
}

/// <summary>
/// Raport wyniku zlecenia: ilość dobra i braki. Liczy się dopiero po zatwierdzeniu kierownika; nadwyżka ponad ilość zlecenia
/// wymaga jawnej decyzji przy zatwierdzeniu. Wynik produkcji nie jest dostawą klientowi ani wykonaniem sprzedaży.
/// </summary>
public partial class ProductionOutputReport : Gr8B.Companies.ICompanyOwned
{
    public long RecId { get; set; }
    public string DataAreaId { get; set; } = null!;
    public long ProductionOrderRecId { get; set; }
    public DateOnly ReportDate { get; set; }
    public decimal GoodQty { get; set; }
    public decimal ScrapQty { get; set; }
    public string? ScrapReason { get; set; }
    public string? Notes { get; set; }
    public Guid RequestKey { get; set; }
    public string Status { get; set; } = ProductionReportStatuses.Reported;

    /// <summary>Część ilości dobrej ponad ilość zlecenia, zaakceptowana jawną decyzją przy zatwierdzeniu.</summary>
    public decimal SurplusQty { get; set; }
    public DateTime ReportedDateTime { get; set; }
    public long ReportedByEmployeeId { get; set; }
    public string ReportedByAccount { get; set; } = null!;
    public DateTime? DecidedDateTime { get; set; }
    public long? DecidedByEmployeeId { get; set; }
    public string? DecidedByAccount { get; set; }
    public string? DecisionReason { get; set; }
}

/// <summary>Odwrócenie raportu (operacji albo wyniku): jedno na raport, z powodem i autorem; raport pozostaje w dzienniku.</summary>
public partial class ProductionReportReversal : Gr8B.Companies.ICompanyOwned
{
    public long RecId { get; set; }
    public string DataAreaId { get; set; } = null!;
    public long? OperationReportRecId { get; set; }
    public long? OutputReportRecId { get; set; }
    public string Reason { get; set; } = null!;
    public DateTime ReversedDateTime { get; set; }
    public long ReversedByEmployeeId { get; set; }
    public string ReversedByAccount { get; set; } = null!;
}
