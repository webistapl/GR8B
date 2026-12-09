using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class TaxGroupDetail
{
    [Key]
    public long RecId { get; set; }

    public long TaxGroupId { get; set; }

    public decimal TaxRate { get; set; }

    public string? CountryCode { get; set; }

    public string? RegionCode { get; set; }

    public string? ItemCategory { get; set; }

    public DateOnly ValidFrom { get; set; }

    public DateOnly? ValidTo { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime CreatedDateTime { get; set; }

    public virtual TaxGroup TaxGroup { get; set; } = null!;
}
