namespace Gr8B.Extensions
{
    using Gr8B.Models;
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;

    public partial class Employee : BaseEntity
    {

        [Key]
        public long RecId { get; set; }

        public string EmployeeCode { get; set; } = null!;

        public string FirstName { get; set; } = null!;

        public string LastName { get; set; } = null!;

        public string? FullName { get; set; }

        public string? Gender { get; set; }

        public DateOnly? BirthDate { get; set; }

        public DateOnly HireDate { get; set; }

        public DateOnly? TerminationDate { get; set; }

        public long? PositionId { get; set; }

        public long? DepartmentId { get; set; }

        public long? ManagerId { get; set; }

        public long? LocationId { get; set; }

        public string? Email { get; set; }

        public string? Phone { get; set; }

        public string? Mobile { get; set; }

        public bool IsActive { get; set; }

        public DateTime CreatedDate { get; set; }

        public DateTime? ModifiedDate { get; set; }

        public string? CreatedBy { get; set; }

        public string? ModifiedBy { get; set; }

        public string? Notes { get; set; }

        public virtual ICollection<CustTable> CustTableCreatedByNavigations { get; set; } = new List<CustTable>();

        public virtual ICollection<CustTable> CustTableModifiedByNavigations { get; set; } = new List<CustTable>();

        public virtual Department? Department { get; set; }

        public virtual ICollection<EmployeeContract> EmployeeContracts { get; set; } = new List<EmployeeContract>();

        public virtual ICollection<EmployeeSkill> EmployeeSkills { get; set; } = new List<EmployeeSkill>();

        public virtual ICollection<InventTable> InventTableCreatedByNavigations { get; set; } = new List<InventTable>();

        public virtual ICollection<InventTable> InventTableModifiedByNavigations { get; set; } = new List<InventTable>();

        public virtual Location? Location { get; set; }

        public virtual Position? Position { get; set; }

        public virtual ICollection<ProjTable> ProjTables { get; set; } = new List<ProjTable>();

        public virtual ICollection<SalesOrder> SalesOrderCreatedUserNavigations { get; set; } = new List<SalesOrder>();

        public virtual ICollection<SalesOrderLine> SalesOrderLineCreatedByNavigations { get; set; } = new List<SalesOrderLine>();

        public virtual ICollection<SalesOrderLine> SalesOrderLineModifiedByNavigations { get; set; } = new List<SalesOrderLine>();


        [NotMapped]
        [InverseProperty("ModifiedByNavigation")]
        public virtual ICollection<SalesOrder> SalesOrderModifiedByNavigations { get; set; } = new List<SalesOrder>();

        public virtual ICollection<SalesOrder> SalesOrderSalesReps { get; set; } = new List<SalesOrder>();
    }
}
