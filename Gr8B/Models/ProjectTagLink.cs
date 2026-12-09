using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class ProjectTagLink
{
    [Key]
    public long RecId { get; set; }

    public long ProjId { get; set; }

    public long TagId { get; set; }

    public bool IsActive { get; set; }

    public virtual ProjTable Proj { get; set; } = null!;

    public virtual ProjectTag Tag { get; set; } = null!;
}
