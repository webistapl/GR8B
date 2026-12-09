using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class PurchOrder
{
    [Key]
    public long RecId { get; set; }

    public string PurchOrderId { get; set; } = null!;

    public string? Description { get; set; }

    public long? VendId { get; set; }

    public DateTime? CreatedDate { get; set; }

    public DateTime? ConfirmedDeliveryDate { get; set; }

    public DateTime? DeliveryDate { get; set; }

    public int PurchOrderStatus { get; set; }

    public string? Memo { get; set; }

    public long? ProjId { get; set; }
}
