using Gr8B.Infrastructure.Attributes;
using Gr8B.Models.Interfaces;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gr8B.Models;
public partial class CrmActivityTable : IAuditableEntity, Gr8B.Companies.ICompanyOwned
{
    public string DataAreaId { get; set; } = null!;

    /// <summary>Token współbieżności (xmin).</summary>
    public uint Version { get; set; }

    [ForeignKey("OpportunityId")]
    public virtual CrmOpportunityTable? Opportunity { get; set; }

    [EntityAppField]
    public string? AppNote { get; set; }

    public DateTime? CreatedDateTime { get; set; }
    public long? CreatedBy { get; set; }
    public DateTime? ModifiedDateTime { get; set; }
    public long? ModifiedBy { get; set; }
    public string? CreatedByAccountId { get; set; }
    public string? ModifiedByAccountId { get; set; }

    [ForeignKey("OwnerId")]
    public virtual Employee? Owner { get; set; }

    [ForeignKey("CustId")]
    public virtual CustTable Cust { get; set; } = null!;
    [ForeignKey("ActivityTypeId")]
    public virtual CrmActivityTypeTable ActivityType { get; set; } = null!;

    [ForeignKey("ContactPersonRecId")]
    public virtual CrmContactPerson? ContactPersonRec { get; set; }
}
