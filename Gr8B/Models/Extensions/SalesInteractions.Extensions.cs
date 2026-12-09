using Gr8B.Infrastructure.Attributes;

namespace Gr8B.Models;

public partial class SalesInteractions
{
    [EntityAppField]
    public string? AppNote { get; set; }
}
