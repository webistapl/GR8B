using System.ComponentModel.DataAnnotations;

namespace Gr8B.Extensions
{
    public class BaseEntity
    {
        [Key]
        public long Recid { get; set; }
    }
}
