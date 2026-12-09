using Gr8B.Infrastructure.Attributes;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gr8B.Models;

public partial class ProdOrder
{
    [EntityAppField]
    [NotMapped]
    public string? AppNote { get; set; }
}
