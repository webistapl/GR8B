using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class InventSerialTable
{
    [Key]
    public long RecId { get; set; }

    public string SerialId { get; set; } = null!;

    public string? SerialName { get; set; }

    public string? Description { get; set; }
}
