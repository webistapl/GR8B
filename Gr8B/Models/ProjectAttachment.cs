using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class ProjectAttachment
{
    [Key]
    public long RecId { get; set; }

    public long ProjId { get; set; }

    public string FileName { get; set; } = null!;

    public string FilePath { get; set; } = null!;

    public string? UploadedBy { get; set; }

    public DateTime UploadedDate { get; set; }

    public bool IsActive { get; set; }

    public virtual ProjTable Proj { get; set; } = null!;
}
