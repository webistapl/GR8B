using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class TaxCompliance
{
    [Key]
    public long RecId { get; set; }

    public string ComplianceCode { get; set; } = null!;

    public string ComplianceName { get; set; } = null!;

    public string? Description { get; set; }

    public decimal? TaxRate { get; set; }

    public bool IsReverseCharge { get; set; }

    public bool IsEu { get; set; }

    public bool IsActive { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime CreatedDateTime { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? ModifiedDateTime { get; set; }

    public virtual ICollection<SalesInvoiceTable> SalesInvoiceTables { get; set; } = new List<SalesInvoiceTable>();
}
