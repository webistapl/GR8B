using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class Bomline
{
    public long RecId { get; set; }

    public long Bomid { get; set; }

    public int ItemId { get; set; }

    public decimal Qty { get; set; }

    public long? UnitId { get; set; }

    public int? Position { get; set; }
}
