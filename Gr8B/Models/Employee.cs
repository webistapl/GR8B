using Gr8B.Infrastructure.Attributes;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gr8B.Models;

public partial class Employee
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
    [EntityAppField]
    [NotMapped]
    public string? CreatedBy { get; set; }
    [EntityAppField]
    [NotMapped]
    public string? ModifiedBy { get; set; }

    public string? Notes { get; set; }

    public virtual ICollection<CrmActivityTable> CrmActivityTables { get; set; } = new List<CrmActivityTable>();

    public virtual ICollection<CrmOpportunityTable> CrmOpportunityTables { get; set; } = new List<CrmOpportunityTable>();

    public virtual ICollection<EmployeeContract> EmployeeContracts { get; set; } = new List<EmployeeContract>();

    public virtual ICollection<EmployeeSkill> EmployeeSkills { get; set; } = new List<EmployeeSkill>();
    [EntityAppField]
    [NotMapped]
    public virtual ICollection<InvoiceAttachment> InvoiceAttachmentSignatureUsers { get; set; } = new List<InvoiceAttachment>();
    [EntityAppField]
    [NotMapped]
    public virtual ICollection<InvoiceAttachment> InvoiceAttachmentUploadedByNavigations { get; set; } = new List<InvoiceAttachment>();

    public virtual Location? Location { get; set; }
    [EntityAppField]
    [NotMapped]
    public virtual ICollection<NumberSequence> NumberSequenceCreatedByNavigations { get; set; } = new List<NumberSequence>();
    [EntityAppField]
    [NotMapped]
    public virtual ICollection<NumberSequence> NumberSequenceModifiedByNavigations { get; set; } = new List<NumberSequence>();
    [EntityAppField]
    [NotMapped]
    public virtual ICollection<PaymentTermsTable> PaymentTermsTableCreatedByNavigations { get; set; } = new List<PaymentTermsTable>();
    [EntityAppField]
    [NotMapped]
    public virtual ICollection<PaymentTermsTable> PaymentTermsTableModifiedByNavigations { get; set; } = new List<PaymentTermsTable>();

    public virtual ICollection<ProjTable> ProjTables { get; set; } = new List<ProjTable>();
    [EntityAppField]
    [NotMapped]
    public virtual ICollection<SalesAgreementLine> SalesAgreementLineCreatedByNavigations { get; set; } = new List<SalesAgreementLine>();
    [EntityAppField]
    [NotMapped]
    public virtual ICollection<SalesAgreementLine> SalesAgreementLineModifiedByNavigations { get; set; } = new List<SalesAgreementLine>();
    [EntityAppField]
    [NotMapped]
    public virtual ICollection<SalesAgreementStatus> SalesAgreementStatusCreatedByNavigations { get; set; } = new List<SalesAgreementStatus>();
    [EntityAppField]
    [NotMapped]
    public virtual ICollection<SalesAgreementStatus> SalesAgreementStatusModifiedByNavigations { get; set; } = new List<SalesAgreementStatus>();
    [EntityAppField]
    [NotMapped]
    public virtual ICollection<SalesAgreementTable> SalesAgreementTableCreatedByNavigations { get; set; } = new List<SalesAgreementTable>();
    [EntityAppField]
    [NotMapped]
    public virtual ICollection<SalesAgreementTable> SalesAgreementTableModifiedByNavigations { get; set; } = new List<SalesAgreementTable>();
    [EntityAppField]
    [NotMapped]
    public virtual ICollection<SalesOrder> SalesOrderCreatedUserNavigations { get; set; } = new List<SalesOrder>();
    [EntityAppField]
    [NotMapped]
    public virtual ICollection<SalesOrderLine> SalesOrderLineClosedByNavigations { get; set; } = new List<SalesOrderLine>();
    [EntityAppField]
    [NotMapped]
    public virtual ICollection<SalesOrderLine> SalesOrderLineCreatedByNavigations { get; set; } = new List<SalesOrderLine>();
    [EntityAppField]
    [NotMapped]
    public virtual ICollection<SalesOrderLine> SalesOrderLineModifiedByNavigations { get; set; } = new List<SalesOrderLine>();
    [EntityAppField]
    [NotMapped]
    public virtual ICollection<SalesOrderLineStatus> SalesOrderLineStatusCreatedByNavigations { get; set; } = new List<SalesOrderLineStatus>();
    [EntityAppField]
    [NotMapped]
    public virtual ICollection<SalesOrderLineStatus> SalesOrderLineStatusModifiedByNavigations { get; set; } = new List<SalesOrderLineStatus>();
    [EntityAppField]
    [NotMapped]
    public virtual ICollection<SalesOrder> SalesOrderModifiedByNavigations { get; set; } = new List<SalesOrder>();

    public virtual ICollection<SalesOrder> SalesOrderSalesReps { get; set; } = new List<SalesOrder>();
    [EntityAppField]
    [NotMapped]
    public virtual ICollection<SalesQuotationLine> SalesQuotationLineCreatedByNavigations { get; set; } = new List<SalesQuotationLine>();
    [EntityAppField]
    [NotMapped]
    public virtual ICollection<SalesQuotationLine> SalesQuotationLineModifiedByNavigations { get; set; } = new List<SalesQuotationLine>();
    [EntityAppField]
    [NotMapped]
    public virtual ICollection<SalesQuotationTable> SalesQuotationTableCreatedByNavigations { get; set; } = new List<SalesQuotationTable>();
    [EntityAppField]
    [NotMapped]
    public virtual ICollection<SalesQuotationTable> SalesQuotationTableModifiedByNavigations { get; set; } = new List<SalesQuotationTable>();
    [EntityAppField]
    [NotMapped]
    public virtual ICollection<ShippingMethodTable> ShippingMethodTableCreatedByNavigations { get; set; } = new List<ShippingMethodTable>();
    [EntityAppField]
    [NotMapped]
    public virtual ICollection<ShippingMethodTable> ShippingMethodTableModifiedByNavigations { get; set; } = new List<ShippingMethodTable>();
}
