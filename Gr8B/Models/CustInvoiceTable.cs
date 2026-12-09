using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class CustInvoiceTable
{
    [Key]
    public long RecId { get; set; }

    public string CustInvoiceId { get; set; } = null!;

    public long CustId { get; set; }

    public string CompanyStreet { get; set; } = null!;

    public string CompanyCity { get; set; } = null!;

    public long CompanyCountry { get; set; }

    public string CompanyZip { get; set; } = null!;

    public string CompanyNip { get; set; } = null!;

    public string CustStreet { get; set; } = null!;

    public string CustCity { get; set; } = null!;

    public long CustCountry { get; set; }

    public string CustZip { get; set; } = null!;

    public string CustNip { get; set; } = null!;

    public DateOnly DocumentDate { get; set; }

    public DateOnly DueDate { get; set; }

    public DateOnly SaleDate { get; set; }

    public long Worker { get; set; }

    public string CompanyBankAccount { get; set; } = null!;

    public string Notes { get; set; } = null!;

    public string CompanyName { get; set; } = null!;

    public string CustName { get; set; } = null!;

    public int CustInvoiceStatus { get; set; }
}
