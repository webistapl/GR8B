using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class WorkCenterResource
{
    public long RecId { get; set; }

    public long WorkCenterId { get; set; }

    public int ResourceType { get; set; }

    public string ResourceCode { get; set; } = null!;

    public string? Description { get; set; }

    public decimal? Capacity { get; set; }

    public bool IsActive { get; set; }

    public virtual ICollection<ProdOrderLine> ProdOrderLines { get; set; } = new List<ProdOrderLine>();

    public virtual WorkCenter WorkCenter { get; set; } = null!;
}
