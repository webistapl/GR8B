using Gr8B.Infrastructure.Attributes;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gr8B.Models;

public partial class SalesInvoiceTable : Gr8B.Companies.ICompanyOwned
{
    /// <summary>Spółka faktury roboczej; klient, projekt i zamówienie muszą należeć do tej samej spółki (złożone FK, TSK-011).</summary>
    public string DataAreaId { get; set; } = null!;

    /// <summary>Token współbieżności (xmin PostgreSQL): zapis nieaktualnej wersji kończy się konfliktem.</summary>
    public uint Version { get; set; }

    [EntityAppField]
    [NotMapped]
    public string? AppNote { get; set; }
}
