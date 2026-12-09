using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class ProdOrderLine
{
    public long RecId { get; set; }

    public string ProdOrderId { get; set; } = null!;

    public int OperationNum { get; set; }

    public long WorkCenterId { get; set; }

    public string? Description { get; set; }

    public decimal? PlannedHours { get; set; }

    public decimal? ActualHours { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public int Status { get; set; }

    public decimal? CompletedQty { get; set; }

    public long? WorkCenterResourceId { get; set; }

    public virtual ICollection<WorkCard> WorkCards { get; set; } = new List<WorkCard>();

    public virtual WorkCenterResource? WorkCenterResource { get; set; }
}
