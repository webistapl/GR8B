using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class SystemUser
{
    [Key]
    public long RecId { get; set; }

    public string UserId { get; set; } = null!;

    public string? Name { get; set; }

    public string? Ailas { get; set; }
}
