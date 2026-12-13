using System;
using System.Collections.Generic;

namespace Gr8B.Models;

public partial class AuditLog
{
    public long RecId { get; set; }

    public long EntityId { get; set; }

    public string EntityType { get; set; } = null!;

    public string ChangeType { get; set; } = null!;

    public DateTime ChangeDate { get; set; }

    /// <summary>Pracownik (RecId) powiązany z kontem; null, gdy zmiana nie wymagała pracownika.</summary>
    public long? ChangedBy { get; set; }

    /// <summary>Konto Identity (tekst, np. GUID) odpowiedzialne za zmianę; nigdy nie jest parsowane do RecId.</summary>
    public string? ChangedByAccountId { get; set; }

    public string? ChangedByName { get; set; }

    public string? ChangeDescription { get; set; }

    public string? OldValues { get; set; }

    public string? NewValues { get; set; }

    public string? IpAddress { get; set; }

    public string? UserAgent { get; set; }
}
