using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class ProdOrderView
{
    public string ProjName { get; set; } = null!;

    public long RecId { get; set; }

    public string? ProdOrderId { get; set; }

    public int? RefTable { get; set; }

    public long? RefAutoNum { get; set; }

    public long? ItemId { get; set; }

    public float? Qty { get; set; }

    public long? UnitId { get; set; }

    public int? ProdOrderStatus { get; set; }

    public long? CustId { get; set; }

    public long? ProjId { get; set; }

    public string CustName { get; set; } = null!;

    public string? ItemName { get; set; }

    public string UnitName { get; set; } = null!;
}
