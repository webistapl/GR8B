using Gr8B.Infrastructure.Attributes;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gr8B.Models;

public partial class SalesQuotationLine
{
    [Key]
    public long RecId { get; set; }

    public long QuotationId { get; set; }

    public int LineNum { get; set; }

    public long ItemId { get; set; }

    public string Description { get; set; } = null!;

    public decimal SalesQty { get; set; }

    public long UnitId { get; set; }

    public decimal SalesPrice { get; set; }

    public decimal? LineDiscountAmount { get; set; }

    public decimal? LineDiscountPercent { get; set; }

    public decimal LineAmount { get; set; }

    public DateTime? RequestedDate { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime CreatedDateTime { get; set; }


    public DateTime? ModifiedDateTime { get; set; }


    public virtual InventTable Item { get; set; } = null!;

    

    public virtual SalesQuotationTable Quotation { get; set; } = null!;

    public virtual ICollection<SalesOrderLine> SalesOrderLines { get; set; } = new List<SalesOrderLine>();

    public virtual UnitTable Unit { get; set; } = null!;
}
