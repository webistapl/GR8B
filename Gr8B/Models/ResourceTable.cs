using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class ResourceTable
{
    public long RecId { get; set; }

    public string ResourceId { get; set; } = null!;

    public string ResourceName { get; set; } = null!;

    public bool IsActive { get; set; }

    public string? Description { get; set; }

    public int ResourceType { get; set; }
}
