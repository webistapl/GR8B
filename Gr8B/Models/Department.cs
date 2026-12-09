using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class Department
{
    public long RecId { get; set; }

    public string DepartmentCode { get; set; } = null!;

    public string DepartmentName { get; set; } = null!;

    public long? ParentDepartmentId { get; set; }

    public long? ManagerId { get; set; }

    public string? CostCenter { get; set; }

    public bool IsActive { get; set; }

    public virtual ICollection<Employee> Employees { get; set; } = new List<Employee>();

    public virtual ICollection<Department> InverseParentDepartment { get; set; } = new List<Department>();

    public virtual Department? ParentDepartment { get; set; }
}
