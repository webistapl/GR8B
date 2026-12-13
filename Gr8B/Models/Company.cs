namespace Gr8B.Models;

/// <summary>
/// Spółka (D02). DataAreaId jest stabilnym, niezmiennym kodem nadawanym przy utworzeniu;
/// nie jest seedowany ani zgadywany (brak spółki zastępczej).
/// </summary>
public partial class Company
{
    public long RecId { get; set; }

    /// <summary>Wielkie litery i cyfry, 2-10 znaków; unikalny, bez edycji po utworzeniu.</summary>
    public string DataAreaId { get; set; } = null!;

    public string CompanyName { get; set; } = null!;

    public bool IsActive { get; set; } = true;

    /// <summary>Token współbieżności (xmin): równoległe operacje administracyjne na spółce nie gubią zmian.</summary>
    public uint Version { get; set; }

    public DateTime CreatedDateTime { get; set; }

    public virtual ICollection<CompanyMembership> Memberships { get; set; } = new List<CompanyMembership>();
}