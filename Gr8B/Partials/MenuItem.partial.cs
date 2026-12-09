using System.ComponentModel.DataAnnotations.Schema;

namespace Gr8B.Models
{
    public partial class MenuItem
    {
        /*
        // Zmień nazwę właściwości nawigacyjnej na tę wygenerowaną przez EF
        public virtual ICollection<MenuItem> InverseParent { get; set; } = new List<MenuItem>();

        // Zachowaj właściwość Parent
        [ForeignKey("ParentId")]
        public virtual MenuItem Parent { get; set; }
        */
        [NotMapped]
        public string FullTitleWithIcon => $"{Icon} {Title}";
    }
}
