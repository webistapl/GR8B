using System;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

/// <summary>Dziennik zmian etapu szansy; wiersze są tylko dopisywane (bez edycji i usuwania w aplikacji).</summary>
public partial class CrmOpportunityStageHistory : Gr8B.Companies.ICompanyOwned
{
    [Key]
    public long RecId { get; set; }

    public string DataAreaId { get; set; } = null!;

    public long OpportunityId { get; set; }

    /// <summary>Etap przed zmianą; null dla etapu początkowego.</summary>
    public long? FromStageId { get; set; }

    public long ToStageId { get; set; }

    public DateTime ChangedDateTime { get; set; }

    public long ChangedBy { get; set; }

    public virtual CrmOpportunityTable Opportunity { get; set; } = null!;

    public virtual CrmOpportunityStageTable? FromStage { get; set; }

    public virtual CrmOpportunityStageTable ToStage { get; set; } = null!;
}
