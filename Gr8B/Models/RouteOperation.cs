using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class RouteOperation
{
    [Key]
    public long RecId { get; set; }

    public long RouteId { get; set; }

    public int OperationNum { get; set; }

    public int WorkCenterId { get; set; }

    public string? Description { get; set; }

    public decimal? StandardHours { get; set; }

    public decimal? SetupHours { get; set; }

    public long? WorkCenterGroupId { get; set; }

    public virtual WorkCenterGroup WorkCenter { get; set; } = null!;
}
