using Gr8B.Infrastructure.Attributes;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gr8B.Models;

public partial class InvoiceAttachment
{
    [EntityAppField]
    [NotMapped]
    public string? AppNote { get; set; }
    [EntityAppField]
    [NotMapped]
    public virtual AttachmentCategory? Category { get; set; }
    [EntityAppField]
    [NotMapped]
    public virtual AttachmentFileType FileType { get; set; } = null!;
    [EntityAppField]
    [NotMapped]
    public virtual SalesInvoiceTable Invoice { get; set; } = null!;
    [EntityAppField]
    [NotMapped]
    public virtual Employee? SignatureUser { get; set; }
    [EntityAppField]
    [NotMapped]
    public virtual Employee UploadedByNavigation { get; set; } = null!;
}
