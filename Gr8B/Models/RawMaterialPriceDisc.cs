using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class RawMaterialPriceDisc
{
    public long RecId { get; set; }

    public long ItemId { get; set; }

    public decimal Price { get; set; }

    public DateTime FromDate { get; set; }

    public DateTime? ToDate { get; set; }

    public float? FromQty { get; set; }

    public float? ToQty { get; set; }

    public string DocumentNumber { get; set; } = null!;

    public DateTime DocumentDate { get; set; }
}
