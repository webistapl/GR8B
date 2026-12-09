using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class WorkCardOperation
{
    public long RecId { get; set; }

    public long WorkCardId { get; set; }

    public int OperationType { get; set; }

    public string? Description { get; set; }

    public decimal? StandardTime { get; set; }

    public decimal? ActualTime { get; set; }

    public int? ResultCode { get; set; }

    public string? Notes { get; set; }

    public long? CompletedBy { get; set; }

    public DateTime? CompletionDate { get; set; }

    public virtual WorkCard WorkCard { get; set; } = null!;
}
