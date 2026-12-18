using Gr8B.Infrastructure.Attributes;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gr8B.Models;

public partial class SalesInvoiceLine : Gr8B.Companies.ICompanyOwned
{
    /// <summary>Spółka pozycji = spółka nagłówka (złożony FK (DataAreaId, InvoiceId), TSK-011).</summary>
    public string DataAreaId { get; set; } = null!;

    /// <summary>
    /// Zamówienie źródłowe pozycji (powtórzone z nagłówka). Złożone FK wiążą pozycję zamówienia z tym zamówieniem,
    /// a zamówienie z zamówieniem nagłówka faktury: pozycja faktury nie wskaże pozycji cudzego zamówienia ani spółki.
    /// </summary>
    public long? SalesOrderId { get; set; }

    [EntityAppField]
    [NotMapped]
    public string? AppNote { get; set; }
}
