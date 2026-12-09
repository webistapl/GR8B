using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class NumberSequnces
{
    public string TableName { get; set; } = null!;

    public string FieldName { get; set; } = null!;

    public string NumsCount { get; set; } = null!;

    public long RecId { get; set; }

    public string? Pre { get; set; }

    public string? Suff { get; set; }
}
