using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class WorkCenterCapability
{
    public long RecId { get; set; }

    public long WorkCenterId { get; set; }

    public int OperationTypeId { get; set; }

    public decimal? EfficiencyFactor { get; set; }

    public decimal? SetupTime { get; set; }

    public virtual WorkCenter WorkCenter { get; set; } = null!;
}
