using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class NumberSequence
{
    public long RecId { get; set; }

    public string Code { get; set; } = null!;

    /// <summary>Kod spółki (Company.DataAreaId), do której należy numerator.</summary>
    public string DataAreaId { get; set; } = null!;

    public string Format { get; set; } = null!;

    public int NextNumber { get; set; }

    public DateTime LastReset { get; set; }

    public bool ResetAnnually { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime CreatedDateTime { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? ModifiedDateTime { get; set; }


}
