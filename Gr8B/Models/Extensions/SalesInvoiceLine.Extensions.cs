using Gr8B.Infrastructure.Attributes;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gr8B.Models;

public partial class SalesInvoiceLine : Gr8B.Companies.ICompanyOwned
{
    /// <summary>Spółka pozycji = spółka nagłówka (złożony FK (DataAreaId, InvoiceId), TSK-011).</summary>
    public string DataAreaId { get; set; } = null!;

    [EntityAppField]
    [NotMapped]
    public string? AppNote { get; set; }
}
