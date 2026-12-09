using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class MenuItem
{
    public int Id { get; set; }

    public string Title { get; set; } = null!;

    public string Url { get; set; } = null!;

    public string? Icon { get; set; }

    public int? ParentId { get; set; }

    public int OrderPosition { get; set; }

    public bool IsActive { get; set; }

    public string? RequiredRole { get; set; }

    public DateTime CreatedDate { get; set; }

    public DateTime? ModifiedDate { get; set; }

    public string? CreatedBy { get; set; }

    public string? ModifiedBy { get; set; }

    public string? MenuGroup { get; set; }

    public bool IsHeader { get; set; }

    public string? CollapseTarget { get; set; }

    public string? IconColor { get; set; }

    public virtual ICollection<MenuItem> InverseParent { get; set; } = new List<MenuItem>();

    public virtual MenuItem? Parent { get; set; }
}
