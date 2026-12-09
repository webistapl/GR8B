using Gr8B.Infrastructure.Attributes;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gr8B.Models;

public partial class SalesOrderLine
{
    [Key]
    public long RecId { get; set; }

    public long SalesOrderId { get; set; }

    public long ItemId { get; set; }

    public decimal? QtyOrdered { get; set; }

    public DateTime? CompletionDate { get; set; }

    public DateTime? OrderedDate { get; set; }

    public long? UnitId { get; set; }

    public decimal? CompletionPercent { get; set; }

    public string? CustItemId { get; set; }

    public string? Description { get; set; }

    public int? SalesLineStatus { get; set; }

    public int? PurchOrderStatus { get; set; }

    public int? ProdTransStatus { get; set; }

    public long? InventGroupId { get; set; }

    public long? SalesCategoryId { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal DiscountPercentage { get; set; }

    public decimal? TotalLineAmount { get; set; }

    public decimal SalesPrice { get; set; }

    public decimal Qty { get; set; }

    public int LineNumber { get; set; }

    public decimal? TaxRate { get; set; }

    public decimal? TaxAmount { get; set; }

    public long? WarehouseId { get; set; }

    public string? BatchNumber { get; set; }

    public string? SerialNumber { get; set; }

    public bool IsClosed { get; set; }

    public DateTime? ClosedDate { get; set; }

    public long? ClosedBy { get; set; }

    public DateTime? CreatedDateTime { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime? ModifiedDateTime { get; set; }

    public long? ModifiedBy { get; set; }

    public long? QuotationLineId { get; set; }
    [EntityAppField]
    [NotMapped]
    public virtual Employee? ClosedByNavigation { get; set; }
    [EntityAppField]
    [NotMapped]
    public virtual Employee? CreatedByNavigation { get; set; }

    public virtual InventGroupTable? InventGroup { get; set; }

    public virtual InventTable Item { get; set; } = null!;
    [EntityAppField]
    [NotMapped]
    public virtual Employee? ModifiedByNavigation { get; set; }

    public virtual SalesQuotationLine? QuotationLine { get; set; }

    public virtual SalesCategory? SalesCategory { get; set; }

    public virtual ICollection<SalesInvoiceLine> SalesInvoiceLines { get; set; } = new List<SalesInvoiceLine>();

    public virtual SalesOrder SalesOrder { get; set; } = null!;

    public virtual UnitTable? Unit { get; set; }
}
