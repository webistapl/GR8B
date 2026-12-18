namespace Gr8B.ViewModels;

/// <summary>
/// Dane wejściowe formularza zamówienia (TSK-025): wyłącznie pola edytowalne przez użytkownika. Numer, status, suma,
/// spółka, autor i daty nie są wiązane z formularza (numer nadaje serwer w numeracji spółki, status i sumę ustala serwer;
/// wersję przekazuje ukryte pole tylko do kontroli współbieżności). Odrębne od <see cref="SalesOrderVM"/> do wyświetlania.
/// </summary>
public class SalesOrderInput
{
    public long RecId { get; set; }

    /// <summary>
    /// Token jednej operacji utworzenia (US-007): nadaje go serwer przy otwarciu formularza i zachowuje przy ponowieniu
    /// oraz przy poprawie błędów walidacji; nowy formularz dostaje nowy token. Nieużywany przy edycji.
    /// </summary>
    public Guid CreateToken { get; set; }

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
