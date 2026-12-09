using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class SalesAgreementLine
{
 [Key]
    public long RecId { get; set; }

    public long AgreementId { get; set; }

    public int LineNum { get; set; }

    public long ItemId { get; set; }

    public string Description { get; set; } = null!;

    public decimal Quantity { get; set; }

    public long UnitId { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal? DiscountPercent { get; set; }

    public decimal? DiscountAmount { get; set; }

    public decimal LineAmount { get; set; }

    public long? TaxGroup { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public decimal? MinOrderQty { get; set; }

    public decimal? MaxOrderQty { get; set; }

    public int? DeliveryLeadTime { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime CreatedDateTime { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? ModifiedDateTime { get; set; }

    public virtual SalesAgreementTable Agreement { get; set; } = null!;

    public virtual Employee? CreatedByNavigation { get; set; }

    public virtual InventTable Item { get; set; } = null!;

    public virtual Employee? ModifiedByNavigation { get; set; }

    public virtual UnitTable Unit { get; set; } = null!;
}
