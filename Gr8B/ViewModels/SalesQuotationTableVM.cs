using Gr8B.Models;

namespace Gr8B.ViewModels;

public class SalesQuotationTableVM
{
    public SalesQuotationTable Quotation { get; set; } = null!;

    public List<SalesQuotationLine> Lines { get; set; } = new();

    public bool IsEditable { get; set; }

    /// <summary>Aktywne towary do wyboru w pozycji (TSK-019); kartoteka nie jest jeszcze per spółka.</summary>
    public List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> Items { get; set; } = new();

    public decimal? TotalAmount => Lines.Sum(x => x.LineAmount);
}
