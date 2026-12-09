using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class InventBatchTable
{
    public long RecId { get; set; }

    public string BatchId { get; set; } = null!;

    public string? BatchName { get; set; }

    public string? Description { get; set; }
}
