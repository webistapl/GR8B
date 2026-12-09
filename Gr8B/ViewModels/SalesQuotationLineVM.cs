namespace Gr8B.ViewModels;

public class SalesQuotationLineVM
{
    public long RecId { get; set; }

    public int LineNumber { get; set; }
    public long QuotationId { get; set; }

    public string? Description { get; set; }

    public decimal Qty { get; set; }

    public decimal SalesPrice { get; set; }

    public decimal DiscountPercentage { get; set; }

    public decimal TotalLineAmount => Qty * SalesPrice * (1 - DiscountPercentage / 100m);

    public string? ItemName { get; set; }

    public string? SalesLineStatus { get; set; }
}
