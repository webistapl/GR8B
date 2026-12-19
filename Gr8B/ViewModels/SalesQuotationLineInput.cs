namespace Gr8B.ViewModels;

/// <summary>Dane wejściowe pozycji oferty z formularza; oferta pochodzi z trasy, spółka i autor z serwera.</summary>
public class SalesQuotationLineInput
{
    public long ItemId { get; set; }

    public string? Description { get; set; }

    public decimal Qty { get; set; }

    /// <summary>Cena jednostkowa; null oznacza brak ceny (nie zero) i jest odrzucane.</summary>
    public decimal? SalesPrice { get; set; }

    /// <summary>Jawne potwierdzenie ceny zero; bez niego cena 0 jest odrzucana po stronie serwera.</summary>
    public bool ConfirmZeroPrice { get; set; }

    public decimal DiscountPercentage { get; set; }

    /// <summary>Rabat kwotowy całej pozycji (po procentowym, D15); 0 = brak.</summary>
    public decimal DiscountAmount { get; set; }

    /// <summary>Token współbieżności pozycji (xmin); wymagany przy edycji.</summary>
    public uint? Version { get; set; }
}