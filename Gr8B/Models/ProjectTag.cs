using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class ProjectTag
{
    [Key]
    public long RecId { get; set; }

    public string TagName { get; set; } = null!;

    public bool IsActive { get; set; }

    public virtual ICollection<ProjectTagLink> ProjectTagLinks { get; set; } = new List<ProjectTagLink>();
}
