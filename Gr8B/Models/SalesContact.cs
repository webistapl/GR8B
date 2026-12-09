using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class SalesContact
{
    [Key]
    public long RecId { get; set; }

    public long CustId { get; set; }

    public string FirstName { get; set; } = null!;

    public string LastName { get; set; } = null!;

    public string? Position { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public bool IsPrimary { get; set; }

    public string? Notes { get; set; }

    public virtual CustTable Cust { get; set; } = null!;

    public virtual ICollection<SalesInteraction> SalesInteractions { get; set; } = new List<SalesInteraction>();
}
