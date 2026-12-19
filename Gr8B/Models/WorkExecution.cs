namespace Gr8B.Models;

public static class WorkExecutionStatuses
{
    public const string Draft = "Draft";
    public const string Submitted = "Submitted";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
    public const string Withdrawn = "Withdrawn";
}

/// <summary>
/// Karta wykonania pracy do zlecenia pracy projektu (OP-11, US-027). Odrębna od istniejących kart produkcyjnych
/// (<see cref="WorkCard"/>). Wykonawca i autor wpisu są rozdzielone, czas to jawny czas trwania (minimalny tryb P08, bez stawek
/// i kosztu). Zaakceptowana karta jest źródłem zatwierdzonej pracy, ale nie jest dostawą ani wykonaniem sprzedaży i nie tworzy
/// dokumentu roboczego.
/// </summary>
public partial class WorkExecutionCard : Gr8B.Companies.ICompanyOwned
{
    public long RecId { get; set; }
    public string DataAreaId { get; set; } = null!;
    public long WorkOrderRecId { get; set; }

    /// <summary>Numer karty w obrębie zlecenia, od 1.</summary>
    public int CardNo { get; set; }
    public Guid RequestKey { get; set; }

    /// <summary>Kto wykonał pracę.</summary>
    public long ExecutorEmployeeId { get; set; }
    public DateOnly WorkDate { get; set; }

    /// <summary>Jawny czas trwania w godzinach (0 &lt; h ≤ 24).</summary>
    public decimal Hours { get; set; }
    public decimal? Qty { get; set; }
    public string? UnitCode { get; set; }
    public string Result { get; set; } = null!;
    public string? Comment { get; set; }
    public string Status { get; set; } = WorkExecutionStatuses.Draft;

    /// <summary>Powód ostatniego odrzucenia lub wycofania.</summary>
    public string? StatusReason { get; set; }

    /// <summary>Kto wpisał kartę (może być kierownik za pracownika).</summary>
    public long CreatedByEmployeeId { get; set; }
    public string CreatedByAccount { get; set; } = null!;
    public DateTime CreatedDateTime { get; set; }
    public uint Version { get; set; }
}

/// <summary>Dziennik decyzji dotyczących karty (przekazanie, akceptacja, odrzucenie, wycofanie); tylko dopisywanie.</summary>
public partial class WorkExecutionReview
{
    public long RecId { get; set; }
    public long CardRecId { get; set; }

    /// <summary>Submit, Approve, Reject albo Withdraw.</summary>
    public string Action { get; set; } = null!;
    public string? Reason { get; set; }
    public DateTime ChangedDateTime { get; set; }
    public long ChangedByEmployeeId { get; set; }
    public string ChangedByAccount { get; set; } = null!;
}

/// <summary>Odwrócenie zaakceptowanej karty (korekta): oryginał zostaje, a jego czas przestaje się liczyć do zatwierdzonej pracy.</summary>
public partial class WorkExecutionReversal
{
    public long RecId { get; set; }
    public long CardRecId { get; set; }
    public string Reason { get; set; } = null!;
    public DateTime ReversedDateTime { get; set; }
    public long ReversedByEmployeeId { get; set; }
    public string ReversedByAccount { get; set; } = null!;
}
