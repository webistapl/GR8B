using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

/// <summary>Słownik etapów szansy; konfigurowalny osobno dla każdej spółki (04-procesy-docelowe-AX2012.md, 5.2).</summary>
public partial class CrmOpportunityStageTable : Gr8B.Companies.ICompanyOwned
{
    [Key]
    public long RecId { get; set; }

    public string DataAreaId { get; set; } = null!;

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
