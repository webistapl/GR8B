using Gr8B.Infrastructure.Attributes;

namespace Gr8B.Models;

public partial class ProjTable : Gr8B.Companies.ICompanyOwned
{
    /// <summary>Spółka właściciel rekordu (TSK-011): klucz alternatywny (DataAreaId, RecId) dla złożonych FK dokumentów.</summary>
    public string DataAreaId { get; set; } = null!;

    [EntityAppField]
    public string? AppNote { get; set; }
}
