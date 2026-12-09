using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class CrmContactPerson
{
    [Key]
    public long RecId { get; set; }

    public long CustAccount { get; set; }

    public string FirstName { get; set; } = null!;

    public string LastName { get; set; } = null!;

    public string FullName { get; set; } = null!;

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public long? Position { get; set; }

    public long? Department { get; set; }

    public bool IsActive { get; set; }

    public bool IsMainContact { get; set; }

    public DateTime CreatedDateTime { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime? ModifiedDateTime { get; set; }

    public long? ModifiedBy { get; set; }

    public virtual ICollection<CrmActivityTable> CrmActivityTables { get; set; } = new List<CrmActivityTable>();

    public virtual ICollection<CrmOpportunityTable> CrmOpportunityTables { get; set; } = new List<CrmOpportunityTable>();

    public virtual CustTable CustAccountNavigation { get; set; } = null!;

    public virtual CrmDepartmentTable? DepartmentNavigation { get; set; }

    public virtual CrmPositionTable? PositionNavigation { get; set; }
}
