using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class UnitTable
{
    [Key]
    public long RecId { get; set; }

    public string UnitId { get; set; } = null!;

    public string UnitName { get; set; } = null!;

    public bool IsActive { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime? CreatedDateTime { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? ModifiedDateTime { get; set; }

    public virtual ICollection<SalesAgreementLine> SalesAgreementLines { get; set; } = new List<SalesAgreementLine>();

    public virtual ICollection<SalesInvoiceLine> SalesInvoiceLines { get; set; } = new List<SalesInvoiceLine>();

    public virtual ICollection<SalesOrderLine> SalesOrderLines { get; set; } = new List<SalesOrderLine>();

    public virtual ICollection<SalesQuotationLine> SalesQuotationLines { get; set; } = new List<SalesQuotationLine>();
}
