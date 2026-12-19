using Gr8B.Infrastructure.Attributes;

namespace Gr8B.Models;

/// <summary>Stabilne kody wyniku szansy (nie RecId słownika). Etap procesu jest osobnym polem.</summary>
public static class OpportunityOutcome
{
    public const string Open = "Open";
    public const string Won = "Won";
    public const string Lost = "Lost";
    public const string Cancelled = "Cancelled";

    public static readonly string[] All = { Open, Won, Lost, Cancelled };

    public static string Label(string outcome) => outcome switch
    {
        Open => "Otwarta",
        Won => "Wygrana",
        Lost => "Przegrana",
        Cancelled => "Anulowana",
        _ => outcome
    };
}

public partial class CrmOpportunityTable : Gr8B.Companies.ICompanyOwned
{
    /// <summary>Spółka właściciel szansy (TSK-017).</summary>
    public string DataAreaId { get; set; } = null!;

    /// <summary>Token współbieżności (PostgreSQL xmin).</summary>
    public uint Version { get; set; }

    /// <summary>Waluta kwoty; wymagana, gdy podano kwotę. Profil walut i zaokrągleń (P06) zostaje do rozstrzygnięcia.</summary>
    public long? CurrencyId { get; set; }

    /// <summary>Prawdopodobieństwo 0-100 (%).</summary>
    public int? Probability { get; set; }

    /// <summary>Źródło szansy (opis dowolny).</summary>
    public string? Source { get; set; }

    /// <summary>Wynik: Open, Won, Lost, Cancelled (<see cref="OpportunityOutcome"/>); odrębny od etapu.</summary>
    public string Outcome { get; set; } = OpportunityOutcome.Open;

    /// <summary>Data zamknięcia (biznesowa); tylko dla wyniku końcowego.</summary>
    public DateOnly? ClosedDate { get; set; }

    /// <summary>Pracownik, który zamknął szansę.</summary>
    public long? ClosedBy { get; set; }

    /// <summary>Powód zamknięcia; wymagany dla przegranej i anulowania.</summary>
    public string? CloseReason { get; set; }

    /// <summary>Zamówienie, którego potwierdzenie (z oferty tej szansy) przyniosło wygraną; tylko dla wyniku Won (TSK-017).</summary>
    public long? WonSalesOrderRecId { get; set; }

    public bool IsOpen => Outcome == OpportunityOutcome.Open;

    [EntityAppField]
    public string? AppNote { get; set; }
}
