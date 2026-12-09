using Gr8B.Models;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Extensions
{
    public partial class EmployeeSkill : BaseEntity
    {
        [Key]
        public long RecId { get; set; }

        public long EmployeeId { get; set; }

        public long SkillId { get; set; }

        public int? Level { get; set; }

        public DateOnly? CertificationDate { get; set; }

        public DateOnly? ExpirationDate { get; set; }

        public virtual Employee Employee { get; set; } = null!;

        public virtual Skill Skill { get; set; } = null!;
    }
}
