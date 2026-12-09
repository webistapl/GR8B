using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class CustInvoiceLine
{
    [Key]
    public long RecId { get; set; }

    public int LineNum { get; set; }

    public long ItemId { get; set; }

    public long InventGroup { get; set; }

    public long UnitId { get; set; }

    public float Qty { get; set; }

    public decimal Price { get; set; }

    public float DiscountAmount { get; set; }

    public float DiscountPercent { get; set; }

    public long Tax { get; set; }

    public float TaxAmount { get; set; }

    public string Note { get; set; } = null!;

    public long CustInvoiceId { get; set; }

    public long? SalesCategoryId { get; set; }
}
