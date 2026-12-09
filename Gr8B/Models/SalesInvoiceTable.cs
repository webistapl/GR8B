using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class SalesInvoiceTable
{
    [Key]
    public long RecId { get; set; }

    public string InvoiceId { get; set; } = null!;

    public long? InvoiceType { get; set; }

    public DateOnly InvoiceDate { get; set; }

    public DateOnly DueDate { get; set; }

    public DateOnly? PostingDate { get; set; }

    public DateOnly? DocumentDate { get; set; }

    public long CurrencyCode { get; set; }

    public decimal? ExchangeRate { get; set; }

    public long? SalesOrderId { get; set; }

    public long? SalesQuotationId { get; set; }

    public long? SalesAgreementId { get; set; }

    public long? DeliveryNoteId { get; set; }

    public long CustId { get; set; }

    public long? ShipToId { get; set; }

    public long? ContactPersonId { get; set; }

    public decimal NetAmount { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal GrossAmount { get; set; }

    public decimal? PaidAmount { get; set; }

    public decimal? OutstandingAmount { get; set; }

    public decimal? DiscountTotal { get; set; }

    public long? InvoiceStatus { get; set; }

    public long? PaymentStatus { get; set; }

    public long? ApprovalStatus { get; set; }

    public bool? IsPosted { get; set; }

    public bool? IsExported { get; set; }

    public long? ProjectId { get; set; }

    public long? CostCenterId { get; set; }

    public bool? IsElectronic { get; set; }

    public Guid? EinvoiceGuid { get; set; }

    public string? FiscalizationId { get; set; }

    public long? TaxCompliance { get; set; }

    public long CreatedBy { get; set; }

    public DateTime? CreatedDateTime { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? ModifiedDateTime { get; set; }

    public long? PostedBy { get; set; }

    public DateTime? PostedDateTime { get; set; }

    public string? Notes { get; set; }

    public string? InternalComments { get; set; }

    public int? AttachmentsCount { get; set; }

    public virtual CustTable Cust { get; set; } = null!;

    public virtual ICollection<InvoiceAttachment> InvoiceAttachments { get; set; } = new List<InvoiceAttachment>();

    public virtual ICollection<InvoicePaymentSchedule> InvoicePaymentSchedules { get; set; } = new List<InvoicePaymentSchedule>();

    public virtual InvoiceStatus? InvoiceStatusNavigation { get; set; }

    public virtual InvoiceType? InvoiceTypeNavigation { get; set; }

    public virtual PaymentStatus? PaymentStatusNavigation { get; set; }

    public virtual ProjTable? Project { get; set; }

    public virtual ICollection<SalesInvoiceLine> SalesInvoiceLines { get; set; } = new List<SalesInvoiceLine>();

    public virtual SalesOrder? SalesOrder { get; set; }

    public virtual TaxCompliance? TaxComplianceNavigation { get; set; }
}
