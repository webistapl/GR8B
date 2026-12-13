namespace Gr8B.ViewModels;

/// <summary>Dane wejściowe pozycji oferty z formularza; oferta pochodzi z trasy, spółka i autor z serwera.</summary>
public class SalesQuotationLineInput
{
    public long ItemId { get; set; }

    public string? Description { get; set; }

    public decimal Qty { get; set; }

    public decimal SalesPrice { get; set; }

    public decimal DiscountPercentage { get; set; }

    /// <summary>Token współbieżności pozycji (xmin); wymagany przy edycji.</summary>
    public uint? Version { get; set; }
}