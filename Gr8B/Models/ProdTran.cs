using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class ProdTran
{
    public long RecId { get; set; }

    public string? ProdTransId { get; set; }

    public int? RefTable { get; set; }

    public long? RefAutonum { get; set; }

    public long? ItemId { get; set; }

    public float? Qty { get; set; }

    public long? CustId { get; set; }

    public int ProdTransStatus { get; set; }

    public long UnitId { get; set; }

    public long? SalesCategoryId { get; set; }
}
