using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class PaymentTermsTable
{
    [Key]
    public long RecId { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public bool IsActive { get; set; }

    public bool IsDefault { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime? CreatedDateTime { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? ModifiedDateTime { get; set; }



    public virtual ICollection<SalesAgreementTable> SalesAgreementTables { get; set; } = new List<SalesAgreementTable>();

    public virtual ICollection<SalesQuotationTable> SalesQuotationTables { get; set; } = new List<SalesQuotationTable>();
}
