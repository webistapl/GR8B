using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class PurchOrderLine
{
    [Key]
    public long RecId { get; set; }

    public long PurchOrderId { get; set; }

    public long? RefSalesOrderLine { get; set; }

    /// <summary>Kartoteka pozycji: RecId InventTable (FK_PurchOrderLine_InventTable, bez usuwania użytej kartoteki).</summary>
    public long ItemId { get; set; }

    public decimal? QtyOrdered { get; set; }

    public DateTime? DeliveryDate { get; set; }

    public DateTime? ConfirmDate { get; set; }

    public decimal? Price { get; set; }

    public long? Unit { get; set; }

    public decimal? QtyRecieved { get; set; }

    public int PurchOrderLineStatus { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal DiscountPercentage { get; set; }

    public decimal TotalAmount { get; set; }
}
