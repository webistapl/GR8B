using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class InvoiceStatus
{
    [Key]
    public long RecId { get; set; }

    public string StatusCode { get; set; } = null!;

    public string StatusName { get; set; } = null!;

    public string? Description { get; set; }

    public bool IsFinal { get; set; }

    public int? WorkflowOrder { get; set; }

    public bool IsActive { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime CreatedDateTime { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? ModifiedDateTime { get; set; }

    public virtual ICollection<SalesInvoiceTable> SalesInvoiceTables { get; set; } = new List<SalesInvoiceTable>();
}
