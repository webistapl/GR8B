using System.ComponentModel.DataAnnotations;

namespace Gr8B.ViewModels;

/// <summary>
/// Formularz roboczego nagłówka oferty (TSK-019). Numer, status, zamówienie, autorstwo i spółka nie są jego polami:
/// numer nadaje serwer w spółce, status roboczy ustawia serwer, a nawigacje EF nie są wymagane przez formularz.
/// </summary>
public class QuotationFormVM
{
    public long RecId { get; set; }

    public uint Version { get; set; }

    /// <summary>
    /// Token jednej operacji utworzenia (US-007): nadaje go serwer przy otwarciu formularza i zachowuje przy ponowieniu
    /// oraz przy poprawie błędów walidacji; nowy formularz dostaje nowy token.
    /// </summary>
    public Guid CreateToken { get; set; }

    /// <summary>Tylko do wyświetlenia (numer nadany przez serwer); nie jest wiązany z formularza.</summary>
    public string? QuotationId { get; set; }

    /// <summary>Tylko do wyświetlenia (status ustawiany akcjami procesu); nie jest wiązany z formularza.</summary>
    public string? StatusName { get; set; }

    [Display(Name = "Data oferty"), DataType(DataType.Date)]
    public DateTime? QuotationDate { get; set; }

    [Display(Name = "Ważna do"), DataType(DataType.Date)]
    public DateTime? ValidUntilDate { get; set; }

    [Display(Name = "Klient")]
    public long CustId { get; set; }

    [Display(Name = "Projekt")]
    public long? ProjectId { get; set; }

    [Display(Name = "Szansa sprzedaży")]
    public long? OpportunityId { get; set; }

    [Display(Name = "Waluta")]
    public long CurrencyCode { get; set; }

    [Display(Name = "Warunki płatności")]
    public long? PaymentTerms { get; set; }

    [Display(Name = "Warunki dostawy")]
    public long? DeliveryTermsId { get; set; }

    [Display(Name = "Uwagi"), StringLength(2000)]
    public string? Notes { get; set; }
}
