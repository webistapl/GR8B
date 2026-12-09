using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class ProdOrder
{
    public string ProdOrderId { get; set; } = null!;

    public long? SalesOrderId { get; set; }

    public long? SalesOrderLineId { get; set; }

    public string? Description { get; set; }

    public long ItemId { get; set; }

    public decimal Qty { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public int Status { get; set; }

    public int? Priority { get; set; }

    public DateTime CreatedDate { get; set; }

    public long? CreatedUser { get; set; }

    public DateTime? ModifiedDate { get; set; }

    public double? CompletionPercent { get; set; }
    [Key]
    public long RecId { get; set; }

    public virtual ICollection<WorkCard> WorkCards { get; set; } = new List<WorkCard>();
}
