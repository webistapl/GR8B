using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class SalesQuotationStatus
{
    [Key]
    public long RecId { get; set; }

    public byte StatusId { get; set; }

    public string StatusCode { get; set; } = null!;

    public string StatusName { get; set; } = null!;

    public string? Description { get; set; }

    public bool IsActive { get; set; }

    public bool IsDefault { get; set; }

    public virtual ICollection<SalesQuotationTable> SalesQuotationTables { get; set; } = new List<SalesQuotationTable>();
}
