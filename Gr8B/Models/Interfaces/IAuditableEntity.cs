using System;

namespace Gr8B.Models.Interfaces
{
    public interface IAuditableEntity
    {
        DateTime? CreatedDateTime { get; set; }
        long? CreatedBy { get; set; }
        DateTime? ModifiedDateTime { get; set; }
        long? ModifiedBy { get; set; }

        /// <summary>Konto Identity (tekst) wykonawcy utworzenia; obok pracownika, nie zamiast niego.</summary>
        string? CreatedByAccountId { get; set; }

        /// <summary>Konto Identity (tekst) wykonawcy ostatniej modyfikacji.</summary>
        string? ModifiedByAccountId { get; set; }
    }
}
