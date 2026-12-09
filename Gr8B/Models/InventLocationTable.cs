using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class InventLocationTable
{
    [Key]
    public long RecId { get; set; }

    public string LocationId { get; set; } = null!;

    public string? LocationName { get; set; }

    public string? Description { get; set; }

    public long? SiteId { get; set; }
}
