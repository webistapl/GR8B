using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class ProjGroup
{
    public string GroupId { get; set; } = null!;

    public string GroupName { get; set; } = null!;

    public long? GroupType { get; set; }

    public long? WorkerResponsible { get; set; }

    public DateOnly? StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public decimal? BudgetAmount { get; set; }

    public bool? IsActive { get; set; }

    public string? Notes { get; set; }
    [Key]
    public long RecId { get; set; }

    public virtual ICollection<ProjTable> ProjTables { get; set; } = new List<ProjTable>();
}
