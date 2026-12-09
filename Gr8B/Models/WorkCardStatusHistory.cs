using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class WorkCardStatusHistory
{
    public long RecId { get; set; }

    public long WorkCardId { get; set; }

    public int? OldStatus { get; set; }

    public int NewStatus { get; set; }

    public DateTime ChangeDate { get; set; }

    public long ChangedBy { get; set; }

    public string? Comments { get; set; }

    public virtual WorkCard WorkCard { get; set; } = null!;
}
