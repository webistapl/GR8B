using Gr8B.Models;

namespace Gr8B.ViewModels;

public class SalesQuotationTableVM
{
    public SalesQuotationTable Quotation { get; set; } = null!;

    public List<SalesQuotationLine> Lines { get; set; } = new();

    public bool IsEditable { get; set; }

    public decimal? TotalAmount => Lines.Sum(x => x.LineAmount);
}
