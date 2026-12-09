using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class SalesInvoiceLine
{
    [Key]
    public long RecId { get; set; }

    public long InvoiceId { get; set; }

    public int LineNumber { get; set; }

    public long LineTypeId { get; set; }

    public long? ItemId { get; set; }

    public string Description { get; set; } = null!;

    public string? DetailedDescription { get; set; }

    public decimal Quantity { get; set; }

    public long UnitId { get; set; }

    public decimal UnitPrice { get; set; }

    public long CurrencyId { get; set; }

    public decimal? ExchangeRate { get; set; }

    public decimal? DiscountPercent { get; set; }

    public decimal? DiscountAmount { get; set; }

    public decimal NetAmount { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal GrossAmount { get; set; }

    public long? TaxGroupId { get; set; }

    public long LineStatusId { get; set; }

    public long? DeliveryNoteId { get; set; }

    public long? SalesOrderLineId { get; set; }

    public long? ProjectId { get; set; }

    public long? CostCenterId { get; set; }

    public string? Glaccount { get; set; }

    public bool? IsManualEntry { get; set; }

    public long CreatedBy { get; set; }

    public DateTime CreatedDateTime { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? ModifiedDateTime { get; set; }

    public virtual CurrencyTable Currency { get; set; } = null!;

    public virtual SalesInvoiceTable Invoice { get; set; } = null!;

    public virtual InventTable? Item { get; set; }

    public virtual InvoiceLineStatus LineStatus { get; set; } = null!;

    public virtual InvoiceLineType LineType { get; set; } = null!;

    public virtual ProjTable? Project { get; set; }

    public virtual SalesOrderLine? SalesOrderLine { get; set; }

    public virtual TaxGroup? TaxGroup { get; set; }

    public virtual UnitTable Unit { get; set; } = null!;
}
