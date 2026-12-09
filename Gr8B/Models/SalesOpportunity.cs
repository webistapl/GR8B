using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class SalesOpportunity
{
    [Key]
    public int RecId { get; set; }

    public long? CustId { get; set; }

    public string Title { get; set; } = null!;

    public decimal? Amount { get; set; }

    public string? Stage { get; set; }

    public int? Probability { get; set; }

    public DateOnly? CloseDate { get; set; }

    public string? Description { get; set; }

    public long? OwnerUserId { get; set; }

    public virtual CustTable? Cust { get; set; }

}
