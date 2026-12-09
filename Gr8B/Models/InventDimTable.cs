using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class InventDimTable
{
    public long RecId { get; set; }

    public long? BatchId { get; set; }

    public long? LocationId { get; set; }

    public long? PalletId { get; set; }

    public long? SiteId { get; set; }

    public long? SerialId { get; set; }

    public long? PackingModeId { get; set; }

    public long? WmslocationId { get; set; }
}
