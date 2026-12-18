namespace Gr8B.ViewModels;

/// <summary>Dokument powiązany z projektem, z odnośnikiem do jego karty (TSK-029).</summary>
public sealed record ProjectDocumentLink(string Kind, string Controller, long Id, string Number, string? Status, DateTime? Date, bool CustomerMismatch);

/// <summary>Karta projektu: nagłówek, dokumenty sprzedaży i historia (zakładki układu AX).</summary>
public class ProjectCardVM
{
    public string DataAreaId { get; set; } = string.Empty;

    public ProjTableVM Project { get; set; } = null!;

    public List<ProjectDocumentLink> Quotations { get; set; } = new();

    public List<ProjectDocumentLink> Orders { get; set; } = new();

    /// <summary>Rozłączne mierniki projektu i otwarte części przed zamknięciem (TSK-030).</summary>
    public Gr8B.Engine.ProjectMeasuresResult? Measures { get; set; }

    /// <summary>Wszystkie zamówienia projektu muszą należeć do klienta projektu (jedna spółka i jeden klient rozliczeniowy).</summary>
    public bool HasCustomerMismatch => Orders.Any(o => o.CustomerMismatch) || Quotations.Any(o => o.CustomerMismatch);
}