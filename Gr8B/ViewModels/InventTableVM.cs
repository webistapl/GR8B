using Gr8B.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Gr8B.ViewModels
{
    public class InventTableVM
    {
        public string ItemId { get; set; } = null!;
        public long RecId { get; set; }
        public double? Length { get; set; }
        public double? Width { get; set; }
        public double? Height { get; set; }
        public double? Weight { get; set; }
        public decimal? PackQty { get; set; }
        public decimal? PalletQty { get; set; }
        public decimal? Price { get; set; }
        public long UnitId { get; set; }
        public string? Ean { get; set; }
        public string? ItemName { get; set; }
        public long VendorId { get; set; }
        public long InventGroupId { get; set; }
        public bool IsActive { get; set; }

        public long CurrencyId { get; set; }
        public long InventTypeId { get; set; }

        // 👇 to tylko do wyświetlania, nie do bindu

        [BindNever]
        public virtual ICollection<SalesOrderLine>? SalesOrderLines { get; set; }
    }

}
