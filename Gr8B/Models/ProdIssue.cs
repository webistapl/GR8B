using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class ProdIssue
{
    [Key]
    public long RecId { get; set; }

    public string ProdOrderId { get; set; } = null!;

    public DateTime IssueDate { get; set; }

    public long? IssuedBy { get; set; }

    public int Status { get; set; }
}
