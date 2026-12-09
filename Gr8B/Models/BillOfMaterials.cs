using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class BillOfMaterials
{
    public int RecId { get; set; }

    public long ItemId { get; set; }

    public string? Version { get; set; }

    public bool IsActive { get; set; }

    public DateOnly? ValidFrom { get; set; }

    public DateOnly? ValidTo { get; set; }
}
