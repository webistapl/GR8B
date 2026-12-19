using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Gr8B.ViewModels
{
    public class InventCreateVM
    {
        public InventTableVM Invent { get; set; }

        [BindNever]
        public IEnumerable<SelectListItem>? VendorList { get; set; }

        [BindNever]
        public IEnumerable<SelectListItem>? CurrencyList { get; set; }

        [BindNever]
        public IEnumerable<SelectListItem>? GroupList { get; set; }

        [BindNever]
        public IEnumerable<SelectListItem>? TypeList { get; set; }

        [BindNever]
        public IEnumerable<SelectListItem>? UnitList { get; set; }
        [BindNever]
        public IEnumerable<SelectListItem>? KindList { get; set; }
        [BindNever]
        public IEnumerable<SelectListItem>? FulfillmentList { get; set; }
        /// <summary>Słowniki bez aktywnej pozycji (np. nowa baza): formularz informuje o nich zamiast podstawiać RecId.</summary>
        [BindNever]
        public IReadOnlyList<string> MissingDictionaries { get; set; } = Array.Empty<string>();

    }
}
