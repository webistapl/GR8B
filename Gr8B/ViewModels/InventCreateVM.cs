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

    }
}
