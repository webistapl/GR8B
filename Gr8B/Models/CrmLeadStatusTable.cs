using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class CrmLeadStatusTable
{
    [Key]
    public long RecId { get; set; }

    public string Name { get; set; } = null!;

    public bool IsDefault { get; set; }

    public bool IsActive { get; set; }

    public DateTime? CreatedDateTime { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime? ModifiedDateTime { get; set; }

    public long? ModifiedBy { get; set; }

    public virtual ICollection<CrmLeadTable> CrmLeadTables { get; set; } = new List<CrmLeadTable>();
}
