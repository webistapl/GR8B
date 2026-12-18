using Gr8B.Infrastructure.Attributes;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gr8B.Models;

public partial class PurchOrderLine
{
    public int LineNumber { get; set; }

    /// <summary>Anulowana niewykonana część; razem z przyjętą nie przekracza zamówionej ilości.</summary>
    public decimal QtyCancelled { get; set; }

    public virtual PurchOrder PurchOrder { get; set; } = null!;

    [EntityAppField]
    [NotMapped]
    public string? AppNote { get; set; }
}
