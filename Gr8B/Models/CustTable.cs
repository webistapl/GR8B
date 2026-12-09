using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class CustTable
{
    [Key]
    public long RecId { get; set; }

    public string CustAlias { get; set; } = null!;

    public string CustName { get; set; } = null!;

    public string? Nip { get; set; }

    public string? Zip { get; set; }

    public string? Street { get; set; }

    public string? City { get; set; }

    public long? Country { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime? CreatedDateTime { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? ModifiedDateTime { get; set; }

    public bool IsActive { get; set; }

    public string? Email { get; set; }

    public string? PhoneNumber { get; set; }

    public long CustomerTypeId { get; set; }

    public virtual ICollection<CrmActivityTable> CrmActivityTables { get; set; } = new List<CrmActivityTable>();

    public virtual ICollection<CrmContactPerson> CrmContactPeople { get; set; } = new List<CrmContactPerson>();

    public virtual ICollection<CrmLeadTable> CrmLeadTables { get; set; } = new List<CrmLeadTable>();

    public virtual ICollection<CrmOpportunityTable> CrmOpportunityTables { get; set; } = new List<CrmOpportunityTable>();

    public virtual CustomerTypeTable CustomerType { get; set; } = null!;

    public virtual ICollection<ProjTable> ProjTables { get; set; } = new List<ProjTable>();

    public virtual ICollection<SalesAgreementTable> SalesAgreementTables { get; set; } = new List<SalesAgreementTable>();

    public virtual ICollection<SalesInvoiceTable> SalesInvoiceTables { get; set; } = new List<SalesInvoiceTable>();

    public virtual ICollection<SalesOpportunity> SalesOpportunities { get; set; } = new List<SalesOpportunity>();

    public virtual ICollection<SalesOrder> SalesOrders { get; set; } = new List<SalesOrder>();

    public virtual ICollection<SalesQuotationTable> SalesQuotationTables { get; set; } = new List<SalesQuotationTable>();
}
