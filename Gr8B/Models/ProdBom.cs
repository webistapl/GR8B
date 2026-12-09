using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class ProdBom
{
    [Key]
    public long RecId { get; set; }

    public long ItemId { get; set; }

    public long Activity { get; set; }

    public float ProdQty { get; set; }

    public long ProdUnitId { get; set; }

    public long ProdItemId { get; set; }

    public long ResourceId { get; set; }
}
