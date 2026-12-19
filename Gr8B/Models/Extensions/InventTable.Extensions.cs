using Gr8B.Companies;
using Gr8B.Infrastructure.Attributes;

namespace Gr8B.Models;

public partial class InventTable : ICompanyOwned
{
    /// <summary>Spółka kartoteki: towary i usługi są prowadzone osobno w każdej spółce (decyzja 4.1 mapy izolacji, 19.12.2026).</summary>
    public string DataAreaId { get; set; } = null!;

    /// <summary>Rodzaj kartoteki: towar albo usługa (<see cref="ItemKinds"/>); stabilny kod, nie RecId słownika.</summary>
    public string ItemKind { get; set; } = null!;

    /// <summary>Sposób realizacji: zakup, produkcja albo praca własna (<see cref="FulfillmentMethods"/>), odrębny od rodzaju.</summary>
    public string FulfillmentMethod { get; set; } = null!;

    /// <summary>Token współbieżności (PostgreSQL xmin).</summary>
    public uint Version { get; set; }

    [EntityAppField]
    public string? AppNote { get; set; }
}

/// <summary>
/// Rodzaj pozycji (proces 5.3): towar albo usługa. Wyrób na zamówienie jest towarem, którego realizacja wymaga produkcji,
/// więc rodzaj nie mówi, jak pozycja jest realizowana (TSK-015, US-008).
/// </summary>
public static class ItemKinds
{
    public const string Goods = "GOODS";
    public const string Service = "SERVICE";
    public static readonly string[] All = { Goods, Service };
    public static string Label(string? code) => code switch { Goods => "Towar", Service => "Usługa", _ => code ?? "" };
}

/// <summary>Sposób realizacji pozycji, odrębny od jej rodzaju: zakup, produkcja albo praca własna.</summary>
public static class FulfillmentMethods
{
    public const string Purchase = "PURCHASE";
    public const string Production = "PRODUCTION";
    public const string OwnWork = "OWN_WORK";
    public static readonly string[] All = { Purchase, Production, OwnWork };
    public static string Label(string? code) => code switch
    {
        Purchase => "Zakup", Production => "Produkcja", OwnWork => "Praca własna", _ => code ?? ""
    };
}
