using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class SalesAgreementTable
{
    [Key]
    public long RecId { get; set; }

    public string AgreementId { get; set; } = null!;

    public DateTime AgreementDate { get; set; }

    public long CustId { get; set; }

    public long AgreementStatus { get; set; }

    public DateTime ValidFromDate { get; set; }

    public DateTime ValidToDate { get; set; }

    public long? PaymentTerms { get; set; }

    public long? DeliveryTermsId { get; set; }

    public long CurrencyCode { get; set; }

    public long? SalesQuotationId { get; set; }

    public long? SalesOrderId { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime CreatedDateTime { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? ModifiedDateTime { get; set; }

    public string? Notes { get; set; }

    public long? ProjectId { get; set; }

    public virtual SalesAgreementStatus AgreementStatusNavigation { get; set; } = null!;

    public virtual Employee? CreatedByNavigation { get; set; }

    public virtual CurrencyTable CurrencyCodeNavigation { get; set; } = null!;

    public virtual CustTable Cust { get; set; } = null!;

    public virtual DeliveryTerm? DeliveryTerms { get; set; }

    public virtual Employee? ModifiedByNavigation { get; set; }

    public virtual PaymentTermsTable? PaymentTermsNavigation { get; set; }

    public virtual ProjTable? Project { get; set; }

    public virtual ICollection<SalesAgreementLine> SalesAgreementLines { get; set; } = new List<SalesAgreementLine>();

    public virtual SalesOrder? SalesOrder { get; set; }

    public virtual SalesQuotationTable? SalesQuotation { get; set; }
}
