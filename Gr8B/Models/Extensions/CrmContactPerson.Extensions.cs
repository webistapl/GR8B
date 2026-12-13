using Gr8B.Infrastructure.Attributes;

namespace Gr8B.Models;

public partial class CrmContactPerson : Gr8B.Companies.ICompanyOwned
{
    /// <summary>Spółka właściciel kontaktu (TSK-015): kontakt może należeć tylko do klienta tej samej spółki (złożony FK).</summary>
    public string DataAreaId { get; set; } = null!;

    /// <summary>Token współbieżności (PostgreSQL xmin).</summary>
    public uint Version { get; set; }

    [EntityAppField]
    public string? AppNote { get; set; }
}
