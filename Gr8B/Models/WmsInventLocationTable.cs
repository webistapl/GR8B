using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class WmsInventLocationTable
{
    public long RecId { get; set; }

    public string WmsLocationId { get; set; } = null!;

    public string? WmsLocationName { get; set; }

    public string? Description { get; set; }

    public long? LocationId { get; set; }
}
