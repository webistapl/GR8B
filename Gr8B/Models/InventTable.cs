using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class InventTable
{
    public string ItemId { get; set; } = null!;
    [Key]
    public long RecId { get; set; }

    public double? Length { get; set; }

    public double? Width { get; set; }

    public double? Height { get; set; }

    public double? Weight { get; set; }

    public decimal? PackQty { get; set; }

    public decimal? PalletQty { get; set; }

    public decimal? Price { get; set; }

    public long UnitId { get; set; }

    public string? Ean { get; set; }

    public string? ItemName { get; set; }

    /// <summary>Dostawca domyślny; opcjonalny (usługa lub praca własna nie wymaga dostawcy).</summary>
    public long? VendorId { get; set; }

    public long InventGroupId { get; set; }

    public bool IsActive { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime? CreatedDateTime { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? ModifiedDateTime { get; set; }

    public long CurrencyId { get; set; }

    public long InventTypeId { get; set; }

    public virtual InventTypeTable InventType { get; set; } = null!;

    public virtual ICollection<SalesAgreementLine> SalesAgreementLines { get; set; } = new List<SalesAgreementLine>();

    public virtual ICollection<SalesInvoiceLine> SalesInvoiceLines { get; set; } = new List<SalesInvoiceLine>();

    public virtual ICollection<SalesOrderLine> SalesOrderLines { get; set; } = new List<SalesOrderLine>();

    public virtual ICollection<SalesQuotationLine> SalesQuotationLines { get; set; } = new List<SalesQuotationLine>();
}
