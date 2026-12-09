using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class CrmOpportunityTable
{
    [Key]
    public long RecId { get; set; }

    public string Title { get; set; } = null!;

    public long? CustId { get; set; }

    public long? LeadId { get; set; }

    public decimal? EstRevenue { get; set; }

    public DateOnly? CloseDate { get; set; }

    public long? StageId { get; set; }

    public long? StatusId { get; set; }

    public long? ResponsibleId { get; set; }

    public DateTime? CreatedDateTime { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime? ModifiedDateTime { get; set; }

    public long? ModifiedBy { get; set; }

    public long? ContactPersonRecId { get; set; }

    public virtual CrmContactPerson? ContactPersonRec { get; set; }

    public virtual CustTable? Cust { get; set; }

    public virtual CrmLeadTable? Lead { get; set; }

    public virtual Employee? Responsible { get; set; }

    public virtual CrmOpportunityStageTable? Stage { get; set; }

    public virtual CrmOpportunityStatusTable? Status { get; set; }
}
