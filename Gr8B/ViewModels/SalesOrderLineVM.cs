using Gr8B.Models;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.ViewModels
{
    public class SalesOrderLineVM
    {
        public long RecId { get; set; }

        [Required(ErrorMessage = "Podaj ilość.")]
        [Range(0.01, 999999, ErrorMessage = "Ilość musi być większa od zera.")]
        public decimal QtyOrdered { get; set; }

        [Required(ErrorMessage = "Podaj cenę.")]
        [Range(0.01, 999999, ErrorMessage = "Cena musi być większa od zera.")]
        public decimal SalesPrice { get; set; }

        [Range(0, 100, ErrorMessage = "Rabat musi być z przedziału 0–100.")]
        public decimal DiscountPercentage { get; set; }

        public string? Description { get; set; }

        public long SalesOrderId { get; set; }

        public uint Version { get; set; }

        public long ItemId { get; set; }

        public DateTime? CompletionDate { get; set; }

        public DateTime? OrderedDate { get; set; }

        public long? UnitId { get; set; }

        public decimal? CompletionPercent { get; set; }

        public string? CustItemId { get; set; }

        public int? SalesLineStatus { get; set; }

        public int? PurchOrderStatus { get; set; }

        public int? ProdTransStatus { get; set; }

        public long? InventGroupId { get; set; }

        public long? SalesCategoryId { get; set; }

        public decimal DiscountAmount { get; set; }

        public decimal? TotalLineAmount { get; set; }

        public decimal Qty { get; set; }

        public int LineNumber { get; set; }

        public decimal? TaxRate { get; set; }

        public decimal? TaxAmount { get; set; }

        public long? WarehouseId { get; set; }

        public string? BatchNumber { get; set; }

        public string? SerialNumber { get; set; }

        public bool IsClosed { get; set; }

        public DateTime? ClosedDate { get; set; }

        public long? ClosedBy { get; set; }

        public DateTime? CreatedDateTime { get; set; }

        public long? CreatedBy { get; set; }

        public DateTime? ModifiedDateTime { get; set; }

        public long? ModifiedBy { get; set; }

        public virtual InventTable Item { get; set; } = null!;
    }
}
