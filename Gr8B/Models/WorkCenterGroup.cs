using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class WorkCenterGroup
{
    public int RecId { get; set; }

    public string Name { get; set; } = null!;

    public long? CostCategoryId { get; set; }

    public virtual ICollection<RouteOperation> RouteOperations { get; set; } = new List<RouteOperation>();
}
