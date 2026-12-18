using Gr8B.Infrastructure.Attributes;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gr8B.Models;

public partial class SalesOrderLine
{
    /// <summary>Token współbieżności (xmin): zmiana lub anulowanie z nieaktualnej pozycji kończy się konfliktem.</summary>
    public uint Version { get; set; }

    [EntityAppField]
    [NotMapped]
    public string? AppNote { get; set; }
}
