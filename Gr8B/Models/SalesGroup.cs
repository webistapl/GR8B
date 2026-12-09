using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class SalesGroup
{
    [Key]
    public long RecId { get; set; }

    public string SalesGroupId { get; set; } = null!;

    public string SalesGroupName { get; set; } = null!;

    public bool IsDisabled { get; set; }

    public string? SalesGroupDescription { get; set; }
}
