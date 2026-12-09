using System.ComponentModel.DataAnnotations;
using Gr8B.Models;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using Gr8B.Resources;

namespace Gr8B.Extensions
{
    public partial class CurrencyTable : BaseEntity
    {
        [Key]
        [Display(Name = "RecId", ResourceType = typeof(Labels))]
        public long RecId { get; set; } // Klucz główny

        [Display(Name = "CurrencyCode", ResourceType = typeof(Labels))]
        public string CurrencyCode { get; set; } = null!;

        [Display(Name = "CurrencyName", ResourceType = typeof(Labels))]
        public string CurrencyName { get; set; } = null!;

        [Display(Name = "IsActive", ResourceType = typeof(Labels))]
        public bool IsActive { get; set; }

        [Display(Name = "CreatedBy", ResourceType = typeof(Labels))]
        public long? CreatedBy { get; set; }

        [Display(Name = "CreatedDateTime", ResourceType = typeof(Labels))]
        public DateTime? CreatedDateTime { get; set; }

        [Display(Name = "ModifiedBy", ResourceType = typeof(Labels))]
        public long? ModifiedBy { get; set; }

        [Display(Name = "ModifiedDateTime", ResourceType = typeof(Labels))]
        public DateTime? ModifiedDateTime { get; set; }

        public virtual ICollection<InventTable> InventTables { get; set; } = new List<InventTable>();

        public virtual ICollection<SalesOrder> SalesOrders { get; set; } = new List<SalesOrder>();
    }

}
