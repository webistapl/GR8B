using System.ComponentModel.DataAnnotations;

namespace Gr8B.Extensions
{
    public class Department : BaseEntity
    {
        [Key]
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
}
