using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class ProjActivity
{
    [Key]
    public long RecId { get; set; }

    public string ActivityId { get; set; } = null!;

    public long ProjId { get; set; }

    public string ActivityName { get; set; } = null!;

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public long Status { get; set; }

    public long Priority { get; set; }

    public string? Notes { get; set; }

    public bool IsActive { get; set; }

    public virtual ProjTable Proj { get; set; } = null!;
}
