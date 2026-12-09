using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class DeliveryTerm
{
    [Key]
    public long RecId { get; set; }

    public string? DeliveryTermCode { get; set; }

    public string? Name { get; set; }

    public string? Description { get; set; }

    public string? IncotermsVersion { get; set; }

    public bool? IsFreightPaidBySeller { get; set; }

    public bool? IsInsuranceIncluded { get; set; }

    public bool? IsActive { get; set; }

    public string? DefaultShippingMethod { get; set; }

    public int? SortOrder { get; set; }

    public virtual ICollection<SalesAgreementTable> SalesAgreementTables { get; set; } = new List<SalesAgreementTable>();

    public virtual ICollection<SalesQuotationTable> SalesQuotationTables { get; set; } = new List<SalesQuotationTable>();
}
