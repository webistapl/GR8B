using Gr8B.Infrastructure.Attributes;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gr8B.Models;

public partial class SalesQuotationTable : Gr8B.Companies.ICompanyOwned
{
    /// <summary>Spółka dokumentu; klient i projekt muszą należeć do tej samej spółki (złożone FK, TSK-011).</summary>
    public string DataAreaId { get; set; } = null!;

    /// <summary>Token współbieżności (xmin PostgreSQL): druga edycja tej samej wersji kończy się konfliktem.</summary>
    public uint Version { get; set; }

    [EntityAppField]
    [NotMapped]
    public string? AppNote { get; set; }

    /// <summary>US-012: oferta źródłowa, z której ta oferta powstała przez „Kopiuj do nowej oferty” (ta sama spółka).</summary>
    public long? CopiedFromQuotationRecId { get; set; }
}
