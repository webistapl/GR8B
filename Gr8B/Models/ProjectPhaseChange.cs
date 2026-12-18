namespace Gr8B.Models;

/// <summary>Dziennik zmian fazy projektu (TSK-029). Wpisy nie są nadpisywane; zamknięcie z wyjątkiem zapisuje powód i otwarte części.</summary>
public class ProjectPhaseChange : Gr8B.Companies.ICompanyOwned
{
    public long RecId { get; set; }

    public string DataAreaId { get; set; } = null!;

    public long ProjectRecId { get; set; }

    public Guid RequestKey { get; set; }

    public string FromPhase { get; set; } = null!;

    public string ToPhase { get; set; } = null!;

    public string? Reason { get; set; }

    /// <summary>Zamknięcie mimo otwartych części (prawo Project.CloseWithException).</summary>
    public bool IsException { get; set; }

    /// <summary>Otwarte części w chwili zamknięcia z wyjątkiem (migawka tekstowa przeglądu).</summary>
    public string? OpenIssues { get; set; }

    public DateTime ChangedDateTime { get; set; }

    public string ChangedByAccount { get; set; } = null!;
}
