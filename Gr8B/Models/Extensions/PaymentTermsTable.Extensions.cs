using Gr8B.Infrastructure.Attributes;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gr8B.Models;

public partial class PaymentTermsTable
{
    [EntityAppField]
    public string? AppNote { get; set; }
    [EntityAppField]
    [NotMapped]
    public virtual Employee? CreatedByNavigation { get; set; }
    [EntityAppField]
    [NotMapped]
    public virtual Employee? ModifiedByNavigation { get; set; }
}
