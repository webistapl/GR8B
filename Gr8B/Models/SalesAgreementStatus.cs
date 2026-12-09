using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class SalesAgreementStatus
{
    [Key]
    public long RecId { get; set; }

    public byte StatusId { get; set; }

    public string StatusCode { get; set; } = null!;

    public string StatusName { get; set; } = null!;

    public string? Description { get; set; }

    public bool IsActive { get; set; }

    public bool IsDefault { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime? CreatedDateTime { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? ModifiedDateTime { get; set; }

    public virtual Employee? CreatedByNavigation { get; set; }

    public virtual Employee? ModifiedByNavigation { get; set; }

    public virtual ICollection<SalesAgreementTable> SalesAgreementTables { get; set; } = new List<SalesAgreementTable>();
}
