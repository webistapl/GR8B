using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class ProjType
{
    [Key]
    public long RecId { get; set; }

    public string TypeId { get; set; } = null!;

    public string TypeName { get; set; } = null!;

    public string? Description { get; set; }

    public bool IsActive { get; set; }

    public virtual ICollection<ProjTable> ProjTables { get; set; } = new List<ProjTable>();
}
