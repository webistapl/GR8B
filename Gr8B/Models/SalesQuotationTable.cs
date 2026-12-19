using Gr8B.Infrastructure.Attributes;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gr8B.Models;

public partial class SalesQuotationTable
{
    [Key]
    public long RecId { get; set; }

    public string QuotationId { get; set; } = null!;

    public DateTime QuotationDate { get; set; }

    public long CustId { get; set; }

    public long SalesQuotationStatus { get; set; }

    public DateTime ValidUntilDate { get; set; }

    public long? PaymentTerms { get; set; }

    public long? DeliveryTermsId { get; set; }

    public long CurrencyCode { get; set; }

    public long? SalesOrderId { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime CreatedDateTime { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? ModifiedDateTime { get; set; }

    public string? Notes { get; set; }

    public long? ProjectId { get; set; }

    /// <summary>Szansa sprzedaży tej samej spółki i klienta (TSK-017); opcjonalna. Jedna szansa może mieć wiele ofert.</summary>
    public long? OpportunityId { get; set; }
    [EntityAppField]
    [NotMapped]
    public virtual Employee? CreatedByNavigation { get; set; }

    public virtual CurrencyTable CurrencyCodeNavigation { get; set; } = null!;

    public virtual CustTable Cust { get; set; } = null!;

    public virtual DeliveryTerm? DeliveryTerms { get; set; }
    [EntityAppField]
    [NotMapped]
    public virtual Employee? ModifiedByNavigation { get; set; }

    public virtual PaymentTermsTable? PaymentTermsNavigation { get; set; }

    public virtual ProjTable? Project { get; set; }

    public virtual ICollection<SalesAgreementTable> SalesAgreementTables { get; set; } = new List<SalesAgreementTable>();

    public virtual SalesOrder? SalesOrder { get; set; }

    public virtual ICollection<SalesQuotationLine> SalesQuotationLines { get; set; } = new List<SalesQuotationLine>();

    public virtual SalesQuotationStatus SalesQuotationStatusNavigation { get; set; } = null!;
}
