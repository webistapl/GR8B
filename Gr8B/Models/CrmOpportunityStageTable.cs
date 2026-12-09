using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class CrmOpportunityStageTable
{
    [Key]
    public long RecId { get; set; }

    public string Name { get; set; } = null!;

    public int Sequence { get; set; }

    public bool IsDefault { get; set; }

    public bool IsActive { get; set; }

    public DateTime? CreatedDateTime { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime? ModifiedDateTime { get; set; }

    public long? ModifiedBy { get; set; }

    public virtual ICollection<CrmOpportunityTable> CrmOpportunityTables { get; set; } = new List<CrmOpportunityTable>();
}
