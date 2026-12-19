using Gr8B.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gr8B.ViewModels
{
    public class CustTableVM
    {
        public long RecId { get; set; }
        [Display(Name = "Alias")]
        public string CustAlias { get; set; } = null!;
        [Display(Name = "Nazwa")]
        public string CustName { get; set; } = null!;

        public string? Nip { get; set; }
        [Display(Name = "Kod pocztowy")]
        public string? Zip { get; set; }

        [Display(Name = "Adres")]
        public string? Street { get; set; }

        [Display(Name = "Miasto")]
        public string? City { get; set; }

        [Display(Name = "Kraj")]
        public long? Country { get; set; }

        public long? CreatedBy { get; set; }

        public DateTime? CreatedDateTime { get; set; }

        public long? ModifiedBy { get; set; }

        public DateTime? ModifiedDateTime { get; set; }

        [Display(Name = "Klient aktywny")]
        public bool IsActive { get; set; }

        public string? Email { get; set; }

        [Display(Name = "Numer telefonu")]
        public string? PhoneNumber { get; set; }

        public long CustomerTypeId { get; set; }
        [ForeignKey("CustomerTypeId")]
        [BindProperty]
        [ValidateNever]
        public CustomerTypeTable CustomerType { get; set; } = null!;

        [Display(Name = "Kraj")]
        public List<SelectListItem> CountryOptions { get; set; } = new();

        [Display(Name = "Rodzaj odbiorcy")]
        public List<SelectListItem> CustTypeOptions { get; set; } = new();

        /// <summary>Komunikaty o brakujących słownikach (nowa spółka/baza); formularz nie podstawia domyślnego RecId.</summary>
        public List<string> DictionaryWarnings { get; set; } = new();

        /// <summary>Podobne kartoteki tej spółki (TSK-015): ostrzeżenie z wyborem istniejącej kartoteki zamiast cichego duplikatu.</summary>
        [ValidateNever]
        public List<Gr8B.Engine.CustomerDuplicate> Duplicates { get; set; } = new();

        /// <summary>Jawne potwierdzenie zapisu mimo wskazanych podobnych kartotek.</summary>
        public bool ConfirmDuplicate { get; set; }

        public virtual ICollection<SalesContact> SalesContacts { get; set; } = new List<SalesContact>();

        public virtual ICollection<SalesInteraction> SalesInteractions { get; set; } = new List<SalesInteraction>();

        public virtual ICollection<SalesOpportunity> SalesOpportunities { get; set; } = new List<SalesOpportunity>();

        public virtual ICollection<SalesOrder> SalesOrders { get; set; } = new List<SalesOrder>();
    }
}
