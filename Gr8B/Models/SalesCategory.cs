using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class SalesCategory
{
    [Key]
    public long RecId { get; set; }

    public string SalesCategoryId { get; set; } = null!;

    public string SalesCategoryName { get; set; } = null!;

    public string Description { get; set; } = null!;

    public bool IsDisabled { get; set; }

    public virtual ICollection<SalesOrderLine> SalesOrderLines { get; set; } = new List<SalesOrderLine>();
}
