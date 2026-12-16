using System.ComponentModel.DataAnnotations;

namespace Gr8B.ViewModels;

/// <summary>Formularz aktywności CRM. Status, zamknięcie, autorstwo i spółka nie są jego polami.</summary>
public class ActivityFormVM
{
    public long RecId { get; set; }
    public uint Version { get; set; }

    [Display(Name = "Klient")]
    public long CustId { get; set; }

    [Display(Name = "Szansa")]
    public long? OpportunityId { get; set; }

    [Display(Name = "Kontakt")]
    public long? ContactPersonRecId { get; set; }

    [Display(Name = "Typ")]
    public long ActivityTypeId { get; set; }

    [Display(Name = "Temat"), StringLength(200)]
    public string? Subject { get; set; }

    [Display(Name = "Opis")]
    public string? Description { get; set; }

    [Display(Name = "Termin"), DataType(DataType.Date)]
    public DateTime? ActivityDate { get; set; }

    [Display(Name = "Odpowiedzialny")]
    public long OwnerId { get; set; }
}

/// <summary>Zakończenie albo anulowanie aktywności: tryb wynika z akcji, powód anulowania jest obowiązkowy.</summary>
public class ActivityCloseVM
{
    public long RecId { get; set; }
    public uint Version { get; set; }
    public bool Cancel { get; set; }
    public string? Subject { get; set; }

    [Display(Name = "Powód / wynik")]
    public string? Reason { get; set; }

    [Display(Name = "Data zamknięcia"), DataType(DataType.Date)]
    public DateOnly ClosedDate { get; set; }
}
