using Gr8B.Infrastructure.Attributes;

namespace Gr8B.Models;

public partial class AuditLog
{
    [EntityAppField]
    public string? AppNote { get; set; }
}
