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

    /// <summary>Wydane wersje (TSK-020), od najnowszej; treść jest migawką z chwili wydania.</summary>
    public List<SalesQuotationVersion> Versions { get; set; } = new();

    /// <summary>Dziennik operacji oferty: wydanie, nowa wersja, przekazanie.</summary>
    public List<SalesQuotationStatusChange> Changes { get; set; } = new();

    public bool IsReleased { get; set; }

    /// <summary>Klucz idempotencji formularza wydania: ponowienie po utracie odpowiedzi zwraca tę samą wersję.</summary>
    public Guid ReleaseKey { get; set; }

    /// <summary>Błędy ostatniej odrzuconej operacji (wydanie, nowa wersja, przekazanie).</summary>
    public List<string> ActionErrors { get; set; } = new();

    /// <summary>Zamówienie utworzone z oferty (TSK-024): numer i RecId do odnośnika.</summary>
    public (long RecId, string Number)? Order { get; set; }

    /// <summary>Typy zamówień do formularza konwersji.</summary>
    public List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> OrderTypes { get; set; } = new();
}
