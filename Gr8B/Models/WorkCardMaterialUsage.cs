using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class WorkCardMaterialUsage
{
    public long RecId { get; set; }

    public long WorkCardId { get; set; }

    public long ItemId { get; set; }

    public decimal QtyUsed { get; set; }

    public long? UnitId { get; set; }

    public string? BatchNumber { get; set; }

    public long? WarehouseId { get; set; }

    public bool? Confirmed { get; set; }

    public virtual WorkCard WorkCard { get; set; } = null!;
}
