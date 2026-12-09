using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class EmployeeContract
{
    [Key]
    public long RecId { get; set; }

    public long EmployeeId { get; set; }

    public int ContractType { get; set; }

    public string ContractNumber { get; set; } = null!;

    public DateOnly StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public decimal? Salary { get; set; }

    public string? Currency { get; set; }

    public decimal? WorkingHours { get; set; }

    public bool IsActive { get; set; }

    public string? Notes { get; set; }

    public virtual Employee Employee { get; set; } = null!;
}
