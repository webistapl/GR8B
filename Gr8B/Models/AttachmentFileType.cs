using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class AttachmentFileType
{
    public long RecId { get; set; }

    public string TypeCode { get; set; } = null!;

    public string TypeName { get; set; } = null!;

    public string MimeType { get; set; } = null!;

    public string FileExtension { get; set; } = null!;

    public bool IsImage { get; set; }

    public int? MaxAllowedSizeKb { get; set; }

    public bool IsActive { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime CreatedDateTime { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? ModifiedDateTime { get; set; }

    public virtual ICollection<InvoiceAttachment> InvoiceAttachments { get; set; } = new List<InvoiceAttachment>();
}
