namespace Gr8B.Models;

/// <summary>
/// Członkostwo konta (globalne Identity) w spółce. UserId wskazuje auth.AspNetUsers.Id logicznie,
/// bez klucza obcego między schematami auth i erp (ADR-001). Cofnięcie ustawia RevokedDateTime
/// i zachowuje ślad; członkostwo aktywne ma RevokedDateTime = null.
/// Członkostwo nie nadaje praw do operacji (US-035) ani nie wynika z roli Admin.
/// </summary>
public partial class CompanyMembership
{
    public long RecId { get; set; }

    public long CompanyRecId { get; set; }

    public string UserId { get; set; } = null!;

    public DateTime CreatedDateTime { get; set; }

    public DateTime? RevokedDateTime { get; set; }

    /// <summary>Token współbieżności (xmin): równoległe nadanie i cofnięcie nie nadpisują się po cichu.</summary>
    public uint Version { get; set; }

    public virtual Company Company { get; set; } = null!;
}