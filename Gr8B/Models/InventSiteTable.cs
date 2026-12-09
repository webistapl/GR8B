using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class InventSiteTable
{
    [Key]
    public long RecId { get; set; }

    public string SiteId { get; set; } = null!;

    public string? SiteName { get; set; }

    public string? Description { get; set; }
}
