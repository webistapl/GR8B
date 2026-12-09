using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class ContractTypeDictionary
{
    public int ContractTypeId { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }
}
