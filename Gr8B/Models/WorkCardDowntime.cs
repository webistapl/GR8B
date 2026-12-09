using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class WorkCardDowntime
{
    public long RecId { get; set; }

    public long WorkCardId { get; set; }

    public DateTime StartTime { get; set; }

    public DateTime? EndTime { get; set; }

    public long ReasonCode { get; set; }

    public string? Description { get; set; }

    public bool? IsPlanned { get; set; }

    public virtual WorkCard WorkCard { get; set; } = null!;
}
