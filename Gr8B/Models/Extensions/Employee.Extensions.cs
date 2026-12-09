using Gr8B.Infrastructure.Attributes;
using Gr8B.Models;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gr8B.Models;

public partial class Employees
{

    [EntityAppField]
    [NotMapped]
    public string? AppNote { get; set; }
}