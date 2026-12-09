using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class VendTable
{
    [Key]
    public long RecId { get; set; }

    public string VendAlias { get; set; } = null!;

    public string VendName { get; set; } = null!;

    public string? Nip { get; set; }

    public string? Zip { get; set; }

    public string? Street { get; set; }

    public string? City { get; set; }

    public long? Country { get; set; }

    public virtual ICollection<ProjTable> ProjTables { get; set; } = new List<ProjTable>();
}
