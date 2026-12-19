using System.ComponentModel.DataAnnotations;

namespace Gr8B.ViewModels;

/// <summary>Pola formularza szansy (TSK-017). Spółka, autor, wynik i znaczniki ustawia serwer, nie formularz.</summary>
public class OpportunityFormVM
{
    public long RecId { get; set; }

    [Display(Name = "Temat")]
    public string? Title { get; set; }

    [Display(Name = "Klient")]
    public long CustId { get; set; }

    [Display(Name = "Kontakt")]
    public long? ContactPersonRecId { get; set; }

    [Display(Name = "Odpowiedzialny")]
    public long ResponsibleId { get; set; }

    [Display(Name = "Źródło")]
    public string? Source { get; set; }

    [Display(Name = "Przewidywane zamknięcie")]
    public DateOnly? ExpectedCloseDate { get; set; }

    [Display(Name = "Kwota netto")]
    public decimal? EstRevenue { get; set; }

    [Display(Name = "Waluta")]
    public long? CurrencyId { get; set; }

    [Display(Name = "Prawdopodobieństwo (%)")]
    public int? Probability { get; set; }

    [Display(Name = "Etap")]
    public long StageId { get; set; }

    public uint Version { get; set; }
}

public class OpportunityCloseVM
{
    public long RecId { get; set; }
    public uint Version { get; set; }
    public string Outcome { get; set; } = Gr8B.Models.OpportunityOutcome.Lost;
    public string? Reason { get; set; }
    public DateOnly ClosedDate { get; set; }
    public string? Title { get; set; }
}

/// <summary>Wiersz oferty na karcie szansy (TSK-017).</summary>
public sealed record OpportunityQuotationRow(long RecId, string? QuotationId, DateTime? QuotationDate, string? StatusName, long? SalesOrderRecId, string? SalesOrderNumber);
