using Gr8B.Infrastructure.Attributes;

namespace Gr8B.Models;

public partial class CustTable : Gr8B.Companies.ICompanyOwned
{
    /// <summary>Spółka właściciel rekordu (TSK-011): klucz alternatywny (DataAreaId, RecId) dla złożonych FK dokumentów.</summary>
    public string DataAreaId { get; set; } = null!;

    /// <summary>Token współbieżności (xmin): wycofanie i edycja z nieaktualnego formularza kończą się konfliktem.</summary>
    public uint Version { get; set; }

    [EntityAppField]
    public string? AppNote { get; set; }
}
