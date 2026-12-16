namespace Gr8B.Models;

/// <summary>
/// Przydział prawa operacji kontu w konkretnej spółce (US-035). Jeden wiersz na (spółka, konto, prawo);
/// cofnięcie ustawia RevokedDateTime i zachowuje ślad. Brak aktywnego wiersza oznacza odmowę.
/// UserId wskazuje auth.AspNetUsers.Id logicznie, bez klucza obcego między schematami (ADR-001).
/// </summary>
public partial class OperationRightAssignment
{
    public long RecId { get; set; }
    public long CompanyRecId { get; set; }
    public string UserId { get; set; } = null!;
    public string RightCode { get; set; } = null!;
    public DateTime GrantedDateTime { get; set; }
    public string GrantedBy { get; set; } = null!;
    public DateTime? RevokedDateTime { get; set; }
    public string? RevokedBy { get; set; }

    /// <summary>Token współbieżności (xmin).</summary>
    public uint Version { get; set; }

    public virtual Company Company { get; set; } = null!;
}

/// <summary>Szablon macierzy rola–prawo: wskazuje, jakie prawa nadaje przydział „wg roli”. Sam nie daje dostępu.</summary>
public partial class RoleOperationRight
{
    public long RecId { get; set; }
    public string RoleName { get; set; } = null!;
    public string RightCode { get; set; } = null!;
}

/// <summary>Dziennik zmian przydziałów i macierzy; tylko dopisywanie.</summary>
public partial class OperationRightChangeLog
{
    public long RecId { get; set; }

    /// <summary>Assignment albo Matrix.</summary>
    public string Kind { get; set; } = null!;
    public long? CompanyRecId { get; set; }
    public string? UserId { get; set; }
    public string? RoleName { get; set; }
    public string RightCode { get; set; } = null!;

    /// <summary>Grant albo Revoke.</summary>
    public string Action { get; set; } = null!;
    public string ActorUserId { get; set; } = null!;
    public DateTime ChangedDateTime { get; set; }

    /// <summary>Np. „Role:Sprzedaż”, gdy przydział powstał z szablonu roli.</summary>
    public string? Source { get; set; }
}
