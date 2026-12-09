using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class RawBom
{
    public long RecId { get; set; }

    public long ItemId { get; set; }

    public long RawItemId { get; set; }

    public float RawQty { get; set; }

    public long RawUnitId { get; set; }

    public long VendId { get; set; }
}
