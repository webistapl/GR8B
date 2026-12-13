using Gr8B.Infrastructure.Attributes;

namespace Gr8B.Models;

public partial class NumberSequence : Gr8B.Companies.ICompanyOwned
{
    [EntityAppField]
    public string? AppNote { get; set; }
}
