using Gr8B.Infrastructure.Attributes;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gr8B.Models;

public partial class SalesOrderLine
{
    /// <summary>Token współbieżności (xmin): zmiana lub anulowanie z nieaktualnej pozycji kończy się konfliktem.</summary>
    public uint Version { get; set; }

    /// <summary>Anulowana niewykonana reszta (OP-04); zamówiona ilość <see cref="Qty"/> pozostaje bez zmian, anulowanie jest osobnym wpisem.</summary>
    public decimal QtyCancelled { get; set; }

    /// <summary>Pozycja wydanej wersji oferty, z której powstała pozycja zamówienia (TSK-023).</summary>
    public long? SourceQuotationVersionLineRecId { get; set; }

    [EntityAppField]
    [NotMapped]
    public string? AppNote { get; set; }
}
