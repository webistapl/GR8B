using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class ProjectPrioryty
{
    [Key]
    public long RecId { get; set; }

    public string Code { get; set; } = null!;

    public string Name { get; set; } = null!;

    public bool IsActive { get; set; }

    public virtual ICollection<ProjTable> ProjTables { get; set; } = new List<ProjTable>();
}
