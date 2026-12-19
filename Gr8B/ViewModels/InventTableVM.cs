using Gr8B.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.ViewModels
{
    /// <summary>
    /// Formularz i karta kartoteki towaru/usługi (TSK-015). Słowniki są wybierane jawnie (null = niewybrane, bez domyślnego
    /// RecId); autorstwo, daty i spółka nie są polami formularza.
    /// </summary>
    public class InventTableVM
    {
        [Display(Name = "Kod")]
        public string? ItemId { get; set; }
        public long RecId { get; set; }
        public uint Version { get; set; }
        [Display(Name = "Długość")]
        public double? Length { get; set; }
        [Display(Name = "Szerokość")]
        public double? Width { get; set; }
        [Display(Name = "Wysokość")]
        public double? Height { get; set; }
        [Display(Name = "Waga")]
        public double? Weight { get; set; }
        [Display(Name = "Ilość w opakowaniu")]
        public decimal? PackQty { get; set; }
        [Display(Name = "Ilość na palecie")]
        public decimal? PalletQty { get; set; }
        [Display(Name = "Cena netto")]
        public decimal? Price { get; set; }
        [Display(Name = "Jednostka")]
        public long? UnitId { get; set; }
        [Display(Name = "EAN")]
        public string? Ean { get; set; }
        [Display(Name = "Nazwa")]
        public string? ItemName { get; set; }
        [Display(Name = "Dostawca domyślny")]
        public long? VendorId { get; set; }
        [Display(Name = "Grupa")]
        public long? InventGroupId { get; set; }
        [Display(Name = "Aktywna")]
        public bool IsActive { get; set; } = true;
        [Display(Name = "Waluta ceny")]
        public long? CurrencyId { get; set; }
        [Display(Name = "Typ produktu")]
        public long? InventTypeId { get; set; }
        [Display(Name = "Rodzaj")]
        public string? ItemKind { get; set; }
        [Display(Name = "Sposób realizacji")]
        public string? FulfillmentMethod { get; set; }

        // Tylko do wyświetlania na karcie (nazwy słowników zamiast RecId), nie do bindu.
        [BindNever] public string? UnitCode { get; set; }
        [BindNever] public string? CurrencyCode { get; set; }
        [BindNever] public string? GroupName { get; set; }
        [BindNever] public string? TypeName { get; set; }
        [BindNever] public string? VendorName { get; set; }
        [BindNever] public bool IsUsed { get; set; }

        [BindNever]
        public virtual ICollection<SalesOrderLine>? SalesOrderLines { get; set; }
    }
}
