using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class Route
{
    [Key]
    public int RecId { get; set; }

    public long ItemId { get; set; }

    public string? Description { get; set; }

    public string? Version { get; set; }

    public bool IsActive { get; set; }
}
