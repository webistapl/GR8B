using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class InvoicePaymentSchedule
{
    [Key]
    public long RecId { get; set; }

    public long InvoiceId { get; set; }

    public string? ScheduleNumber { get; set; }

    public DateOnly DueDate { get; set; }

    public decimal Amount { get; set; }

    public long StatusId { get; set; }

    public DateOnly? PaidDate { get; set; }

    public long? PaymentMethodId { get; set; }

    public decimal? ActualAmount { get; set; }

    public string? BankTransactionRef { get; set; }

    public string? Notes { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime CreatedDateTime { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? ModifiedDateTime { get; set; }

    public virtual SalesInvoiceTable Invoice { get; set; } = null!;

    public virtual PaymentMethod? PaymentMethod { get; set; }

    public virtual PaymentScheduleStatus Status { get; set; } = null!;
}
