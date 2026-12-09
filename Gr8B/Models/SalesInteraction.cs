using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class SalesInteraction
{
    [Key]
    public long RecId { get; set; }

    public long CustId { get; set; }

    public long? ContactId { get; set; }

    public string InteractionType { get; set; } = null!;

    public string Subject { get; set; } = null!;

    public string? Description { get; set; }

    public DateTime InteractionDate { get; set; }

    public int? DurationMinutes { get; set; }

    public string? Status { get; set; }

    public long OwnerUserId { get; set; }

    public virtual SalesContactsDel? Contact { get; set; }

    public virtual CustTable Cust { get; set; } = null!;

}
