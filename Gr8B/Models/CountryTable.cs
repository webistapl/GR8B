using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class CountryTable
{
    public long RecId { get; set; }

    public string CountryName { get; set; } = null!;

    public string CountryAlias { get; set; } = null!;
}
