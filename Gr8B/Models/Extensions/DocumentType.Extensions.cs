using Gr8B.Infrastructure.Attributes;
using System.ComponentModel.DataAnnotations;

namespace Gr8B.Models;

public partial class DocumentType
{
    
    [EntityAppField]
    public string? AppNote { get; set; }
}
