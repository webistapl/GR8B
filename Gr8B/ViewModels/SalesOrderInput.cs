namespace Gr8B.ViewModels;

/// <summary>
/// Dane wejściowe formularza zamówienia (TSK-025): wyłącznie pola edytowalne przez użytkownika. Status, suma, spółka,
/// autor, daty i token wersji dokumentu nie są wiązane z formularza (status i sumę ustala serwer; wersję przekazuje
/// ukryte pole tylko do kontroli współbieżności). Odrębne od <see cref="SalesOrderVM"/>, który służy do wyświetlania.
/// </summary>
public class SalesOrderInput
{
    public long RecId { get; set; }

    public string? SalesOrderId { get; set; }

    public string? Description { get; set; }

    public long? CustId { get; set; }

    public string? ExtSalesOrderId { get; set; }

    public long OrderTypeId { get; set; }

    public long? ProjId { get; set; }

    /// <summary>Handlowiec; brak wartości przy tworzeniu oznacza bieżącego pracownika, przy edycji pozostawia dotychczasowego.</summary>
    public long? SalesRepId { get; set; }

    public DateTime? ExpectedShipDate { get; set; }

    public long? CurrencyCode { get; set; }

    public long? PaymentTermsId { get; set; }

    public long? ShippingMethodId { get; set; }

    /// <summary>Token współbieżności widziany w formularzu (xmin); wymagany przy edycji.</summary>
    public uint Version { get; set; }
}
