using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class InvoiceAttachment
{
    [Key]
    public long RecId { get; set; }

    public long InvoiceId { get; set; }

    public string? AttachmentNumber { get; set; }

    public string FileName { get; set; } = null!;

    public long FileTypeId { get; set; }

    public int FileSizeKb { get; set; }

    public string? StoragePath { get; set; }

    public string? StorageSystem { get; set; }

    public long? CategoryId { get; set; }

    public bool? IsSigned { get; set; }

    public DateTime? SignatureDate { get; set; }

    public long? SignatureUserId { get; set; }

    public string? Description { get; set; }

    public int? Version { get; set; }

    public bool? IsCurrentVersion { get; set; }

    public long UploadedBy { get; set; }

    public DateTime UploadedOn { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? ModifiedOn { get; set; }

    public string? Checksum { get; set; }


}
