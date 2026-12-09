using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class WorkCardQualityCheck
{
    public long RecId { get; set; }

    public long WorkCardId { get; set; }

    public int CheckType { get; set; }

    public int? CheckResult { get; set; }

    public long? InspectorId { get; set; }

    public DateTime? CheckDate { get; set; }

    public string? Notes { get; set; }

    public string? DocumentReference { get; set; }

    public virtual WorkCard WorkCard { get; set; } = null!;
}
