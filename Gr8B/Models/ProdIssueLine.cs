using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class ProdIssueLine
{
    [Key]
    public long RecId { get; set; }

    public long IssueId { get; set; }

    public long ItemId { get; set; }

    public decimal Qty { get; set; }

    public long? UnitId { get; set; }

    public int? WarehouseId { get; set; }

    public int? LocationId { get; set; }
}
