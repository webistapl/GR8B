using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class ProdOrderComponent
{
    public long RecId { get; set; }

    public string ProdOrderId { get; set; } = null!;

    public long ItemId { get; set; }

    public decimal QtyRequired { get; set; }

    public decimal? QtyIssued { get; set; }

    public long? UnitId { get; set; }

    public long? WarehouseId { get; set; }

    public long? LocationId { get; set; }
}
