using Gr8B.Infrastructure.Attributes;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gr8B.Models;

public partial class SalesQuotationLine : Gr8B.Companies.ICompanyOwned
{
    /// <summary>Spółka pozycji = spółka nagłówka (złożony FK (DataAreaId, QuotationId), TSK-012).</summary>
    public string DataAreaId { get; set; } = null!;

    /// <summary>Token współbieżności (xmin PostgreSQL): inline-owa edycja nieaktualnej wersji kończy się konfliktem.</summary>
    public uint Version { get; set; }

    [EntityAppField]
    [NotMapped]
    public string? AppNote { get; set; }
    [EntityAppField]
    [NotMapped]
    public virtual Employee? CreatedByNavigation { get; set; }
    [EntityAppField]
    [NotMapped]
    public long? ModifiedBy { get; set; }

    [EntityAppField]
    [NotMapped]
    public virtual Employee? ModifiedByNavigation { get; set; }
}
