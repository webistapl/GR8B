using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class VActiveTaxGroup
{
    public long RecId { get; set; }

    public string TaxGroupCode { get; set; } = null!;

    public string TaxGroupName { get; set; } = null!;

    public string? Description { get; set; }

    public decimal TaxRate { get; set; }

    public string TaxType { get; set; } = null!;

    public bool IsActive { get; set; }

    public bool IsDefault { get; set; }

    public bool IsReverseCharge { get; set; }

    public bool IsEu { get; set; }

    public string? Glaccount { get; set; }

    public DateOnly? ValidFrom { get; set; }

    public DateOnly? ValidTo { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime CreatedDateTime { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? ModifiedDateTime { get; set; }

    public decimal? ActualTaxRate { get; set; }

    public string? CountryCode { get; set; }

    public string? RegionCode { get; set; }
}
