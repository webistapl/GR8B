using Gr8B.Models;
using Gr8B.Resources;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Extensions
{
    public partial class CustomerTypeTable : BaseEntity
    {
        [Key]
        [Display(Name = "RecId", ResourceType = typeof(Labels))]
        public long RecId { get; set; }

        public string TypeCode { get; set; } = null!;

        public string TypeName { get; set; } = null!;

        public bool IsActive { get; set; }

        public long? CreatedBy { get; set; }

        public DateTime? CreatedDateTime { get; set; }

        public long? ModifiedBy { get; set; }

        public DateTime? ModifiedDateTime { get; set; }

        public virtual ICollection<CustTable> CustTables { get; set; } = new List<CustTable>();
    }
}
