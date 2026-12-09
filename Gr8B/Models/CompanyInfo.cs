using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class CompanyInfo
{
    public long RecId { get; set; }

    public string CompanyName { get; set; } = null!;

    public string? CompanyAddressStreet { get; set; }

    public string? CompanyAddressCity { get; set; }

    public string? CompanyAddressZip { get; set; }

    public string? CompanyPhone { get; set; }

    public string? CompanyEmail { get; set; }

    public string? CompanyWebPage { get; set; }

    public string? Nip { get; set; }

    public string? Regon { get; set; }

    public string? CompanyBankAccount { get; set; }
}
