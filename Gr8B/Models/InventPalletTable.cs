using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class InventPalletTable
{
    [Key]
    public long RecId { get; set; }

    public string PalletId { get; set; } = null!;

    public string? PalletName { get; set; }

    public string? Description { get; set; }
}
