using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class Departments
{
    public long RecId { get; set; }

    public string DepartmentCode { get; set; } = null!;

    public string DepartmentName { get; set; } = null!;

    public long? ParentDepartmentId { get; set; }

    public long? ManagerId { get; set; }

    public string? CostCenter { get; set; }

    public bool IsActive { get; set; }

    public virtual ICollection<Employees> Employees { get; set; } = new List<Employees>();

    public virtual ICollection<Departments> InverseParentDepartment { get; set; } = new List<Departments>();

    public virtual Departments? ParentDepartment { get; set; }
}
