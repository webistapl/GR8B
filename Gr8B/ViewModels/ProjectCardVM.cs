namespace Gr8B.ViewModels;

/// <summary>Dokument powiązany z projektem, z odnośnikiem do jego karty (TSK-029).</summary>
public sealed record ProjectDocumentLink(string Kind, string Controller, long Id, string Number, string? Status, DateTime? Date, bool CustomerMismatch);

/// <summary>Wpis dziennika zmian fazy projektu na karcie (TSK-029).</summary>
public sealed record ProjectPhaseHistoryRow(DateTime ChangedDateTime, string From, string To, string? Reason, bool IsException, string? OpenIssues, string By);

/// <summary>Karta projektu: nagłówek, dokumenty sprzedaży i historia (zakładki układu AX).</summary>
public class ProjectCardVM
{
    public string DataAreaId { get; set; } = string.Empty;

    public ProjTableVM Project { get; set; } = null!;

    public List<ProjectDocumentLink> Quotations { get; set; } = new();

    public List<ProjectDocumentLink> Orders { get; set; } = new();

    /// <summary>Rozłączne mierniki projektu i otwarte części przed zamknięciem (TSK-030).</summary>
    public Gr8B.Engine.ProjectMeasuresResult? Measures { get; set; }

    /// <summary>Faza procesu projektu (stabilny kod) i przejścia dozwolone z niej (TSK-029).</summary>
    public string PhaseCode { get; set; } = Gr8B.Engine.ProjectPhaseCodes.Created;

    public IReadOnlyList<string> AllowedPhases { get; set; } = Array.Empty<string>();

    /// <summary>Wersja wiersza projektu (xmin) dla formularza zmiany fazy: stary formularz jest odrzucany.</summary>
    public uint ProjectVersion { get; set; }

    public List<ProjectPhaseHistoryRow> PhaseHistory { get; set; } = new();

    /// <summary>Błędy ostatniej próby zmiany fazy (po przekierowaniu).</summary>
    public List<string> PhaseErrors { get; set; } = new();

    /// <summary>Wszystkie zamówienia projektu muszą należeć do klienta projektu (jedna spółka i jeden klient rozliczeniowy).</summary>
    public bool HasCustomerMismatch => Orders.Any(o => o.CustomerMismatch) || Quotations.Any(o => o.CustomerMismatch);
}