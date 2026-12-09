using Gr8B.Infrastructure.Attributes;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gr8B.Models;

public partial class SalesQuotationTable
{
    [EntityAppField]
    [NotMapped]
    public string? AppNote { get; set; }
}
