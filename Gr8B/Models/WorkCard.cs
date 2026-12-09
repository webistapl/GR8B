using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class WorkCard
{
    public string WorkCardId { get; set; } = null!;

    public long? ProdOrderId { get; set; }

    public long? ProdOrderLineId { get; set; }

    public long WorkCenterId { get; set; }

    public long? WorkCenterResourceId { get; set; }

    public long WorkerId { get; set; }

    public DateTime? PlannedStart { get; set; }

    public DateTime? PlannedEnd { get; set; }

    public DateTime? ActualStart { get; set; }

    public DateTime? ActualEnd { get; set; }

    public int Status { get; set; }

    public int? Priority { get; set; }

    public decimal QtyPlanned { get; set; }

    public decimal? QtyCompleted { get; set; }

    public DateTime CreatedDate { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime? LastUpdated { get; set; }

    public long RecId { get; set; }

    public virtual ProdOrder? ProdOrder { get; set; }

    public virtual ProdOrderLine? ProdOrderLine { get; set; }

    public virtual ICollection<WorkCardDowntime> WorkCardDowntimes { get; set; } = new List<WorkCardDowntime>();

    public virtual ICollection<WorkCardMaterialUsage> WorkCardMaterialUsages { get; set; } = new List<WorkCardMaterialUsage>();

    public virtual ICollection<WorkCardOperation> WorkCardOperations { get; set; } = new List<WorkCardOperation>();

    public virtual ICollection<WorkCardQualityCheck> WorkCardQualityChecks { get; set; } = new List<WorkCardQualityCheck>();

    public virtual ICollection<WorkCardStatusHistory> WorkCardStatusHistories { get; set; } = new List<WorkCardStatusHistory>();

    public virtual WorkCenter WorkCenter { get; set; } = null!;
}
