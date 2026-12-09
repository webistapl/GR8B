using Gr8B.Infrastructure.Attributes;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gr8B.Models;

public partial class CrmActivityTable
{
    [Key]
    public long RecId { get; set; }

    public long CustId { get; set; }

    public long ActivityTypeId { get; set; }

    public string? Subject { get; set; }

    public string? Description { get; set; }

    public DateTime ActivityDate { get; set; }

    public long? OwnerId { get; set; }

    public long? ContactPersonRecId { get; set; }

    

    


}
