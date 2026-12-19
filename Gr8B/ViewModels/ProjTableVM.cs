using Gr8B.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Mvc;

namespace Gr8B.ViewModels;

public class ProjTableVM
{
    public long RecId { get; set; }

    /// <summary>Wersja projektu (xmin) z chwili otwarcia formularza; nieaktualna daje konflikt zamiast nadpisania.</summary>
    public uint Version { get; set; }

    /// <summary>
    /// Token jednej operacji utworzenia (US-007): nadaje go serwer przy otwarciu formularza i zachowuje przy ponowieniu
    /// oraz przy poprawie błędów walidacji; nowy formularz dostaje nowy token.
    /// </summary>
    public Guid CreateToken { get; set; }

    /// <summary>Numer nadany przez serwer w numeracji spółki; tylko do wyświetlenia, nie jest przenoszony do encji.</summary>
    [Display(Name = "Numer projektu")]
    public string? ProjId { get; set; }

    [Display(Name = "Nazwa projektu")]

[Remote(action: "IsProjNameAvailable", controller: "ProjTables", ErrorMessage = "Taka nazwa projektu już istnieje.")]
public string ProjName { get; set; } = null!;


    [Display(Name = "Opis")]
    public string? Description { get; set; }

    [Display(Name = "Status projektu")]
    public long? ProjStatus { get; set; }


    [Display(Name = "Typ projektu")]
    public long? ProjType { get; set; }

    [Display(Name = "Grupa projektu")]
    public long? ProjGroupId { get; set; }

    [Display(Name = "Data rozpoczęcia")]
    [DataType(DataType.Date)]
    public DateTime? StartDate { get; set; }

    [Display(Name = "Data zakończenia")]
    [DataType(DataType.Date)]
    public DateTime? EndDate { get; set; }

    [Display(Name = "Kierownik projektu")]
    public long? ManagerId { get; set; }

    [Display(Name = "Waluta")]
    public string? CurrencyCode { get; set; }

    [Display(Name = "Utworzono")]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd HH:mm}", ApplyFormatInEditMode = true)]
    public DateTime CreatedDate { get; set; }

    [Display(Name = "Zmodyfikowano")]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd HH:mm}", ApplyFormatInEditMode = true)]
    public DateTime? ModifiedDate { get; set; }

    [Display(Name = "Utworzył")]
    public string? CreatedBy { get; set; }

    [Display(Name = "Zmodyfikował")]
    public string? ModifiedBy { get; set; }

    [Display(Name = "Aktywny")]
    public bool IsActive { get; set; }

    [Display(Name = "Priorytet")]
    public long? ProjPriority { get; set; }

    [Display(Name = "Budżet")]
    [DataType(DataType.Currency)]
    public decimal? BudgetAmount { get; set; }

    [Display(Name = "Koszt rzeczywisty")]
    [DataType(DataType.Currency)]
    public decimal? ActualAmount { get; set; }

    [Display(Name = "Notatki")]
    public string? Notes { get; set; }

    [Display(Name = "Klient")]
    public long? CustId { get; set; }

    [Display(Name = "Dostawca")]
    public long? VendId { get; set; }

    [Display(Name = "Faza projektu")]
    public long? PhaseId { get; set; }

    [Display(Name = "Poziom ryzyka")]
    public long? RiskLevelId { get; set; }

    [Display(Name = "Postęp [%]")]
    public int? ProgressPercent { get; set; }

    [Display(Name = "Projekt nadrzędny")]
    public long? ParentProjId { get; set; }

    // 👉 Nazwy opisowe z relacji (np. do tabeli klienta, dostawcy)
    public string? CustomerName { get; set; }
    public string? VendorName { get; set; }
    public string? ManagerName { get; set; }
    public string? ProjTypeName { get; set; }
    public string? PhaseName { get; set; }
    public string? RiskLevelName { get; set; }

    // 👉 Dropdowny do selectów
    public List<SelectListItem>? CustomerOptions { get; set; }
    public List<SelectListItem>? VendorOptions { get; set; }
    public List<SelectListItem>? ManagerOptions { get; set; }
    public List<SelectListItem>? ProjTypeOptions { get; set; }
    public List<SelectListItem>? PhaseOptions { get; set; }
    public List<SelectListItem>? RiskLevelOptions { get; set; }
    public List<SelectListItem>? ProjStatusOptions { get; set; }
    public List<SelectListItem>? ProjPriorityOptions { get; set; }

    
    public virtual CurrencyTable? CurrencyCodeNavigation { get; set; }

    public virtual ICollection<ProjTable> InverseParentProj { get; set; } = new List<ProjTable>();

    public virtual Employee? Manager { get; set; }

    public virtual ProjTable? ParentProj { get; set; }

    public virtual ProjectPhase? Phase { get; set; }

    public virtual ICollection<ProjActivity> ProjActivities { get; set; } = new List<ProjActivity>();

    public virtual ProjGroup? ProjGroup { get; set; }

    public virtual ProjectPrioryty? ProjPriorityNavigation { get; set; }

    public virtual ProjectStatus? ProjStatusNavigation { get; set; }

    public virtual ProjType? ProjTypeNavigation { get; set; }

    public virtual ICollection<ProjectAttachment> ProjectAttachments { get; set; } = new List<ProjectAttachment>();

    public virtual ICollection<ProjectTagLink> ProjectTagLinks { get; set; } = new List<ProjectTagLink>();

    public virtual ICollection<SalesOrder> SalesOrders { get; set; } = new List<SalesOrder>();


    public virtual ProjectStatus? ProjStatusTable { get; set; }

    public virtual ProjType? ProjTypeTable { get; set; }

    public virtual CustTable? Cust { get; set; }

    public virtual VendTable? Vend { get; set; }

    public virtual RiskLevel? RiskLevel { get; set; }

}

