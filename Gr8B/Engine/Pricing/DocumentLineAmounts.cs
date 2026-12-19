namespace Gr8B.Engine.Pricing;

/// <summary>
/// US-011 / TSK-022: jeden wzór kwot pozycji dla oferty, zamówienia i faktury roboczej, liczony przez <see cref="LineCalculator"/>
/// (D15: rabat procentowy, następnie kwotowy całej pozycji; bez rabatu nagłówka; VAT od zaokrąglonego netto).
/// <para>
/// Precyzja i zaokrąglenie należą do profilu P06, który nie jest jeszcze zatwierdzony (US-032). Do tego czasu dokumenty robocze
/// używają jawnie nazwanych profili roboczych, odpowiadających dotychczasowym regułom (bez nowej decyzji biznesowej):
/// <list type="bullet">
/// <item><see cref="QuotationProfileVersion"/> — oferta bez zaokrąglenia biznesowego, do 6 miejsc zapisu (decyzja #151);</item>
/// <item><see cref="OrderProfileVersion"/> — zamówienie i dokumenty z niego: dotychczasowe 2 miejsca, połowa w górę.</item>
/// </list>
/// Profile robocze nie są zatwierdzone, więc nie otwierają wydania, potwierdzenia, zatwierdzenia rozliczenia ani eksportu.
/// </para>
/// </summary>
public static class DocumentLineAmounts
{
    public const string QuotationProfileVersion = "ROBOCZY-OFERTA-6-1";
    public const string OrderProfileVersion = "ROBOCZY-ZAMOWIENIE-2-HALF-UP-1";

    /// <summary>Podatek nie wchodzi w kwotę netto; kod techniczny dla obliczeń bez stawki.</summary>
    private static readonly TaxRate NetOnly = TaxRate.NotSubject("NETTO");

    public static CalculationProfile Quotation(string? currencyCode = null)
        => new(QuotationProfileVersion, Currency(currencyCode), 6, MidpointRounding.AwayFromZero, IsApproved: false);

    public static CalculationProfile Order(string? currencyCode = null)
        => new(OrderProfileVersion, Currency(currencyCode), 2, MidpointRounding.AwayFromZero, IsApproved: false);

    private static string Currency(string? code) => string.IsNullOrWhiteSpace(code) ? "?" : code;

    /// <summary>Pełny wynik pozycji (netto, podatek, brutto). Stawka w procentach (23 = 23%).</summary>
    public static LineResult Calculate(CalculationProfile profile, decimal qty, decimal price, decimal discountPercent, decimal discountAmount, TaxRate? tax = null)
        => LineCalculator.Calculate(new LineInput(qty, price, discountPercent, discountAmount, tax ?? NetOnly, ZeroPriceConfirmed: true), profile);

    /// <summary>Kwota netto pozycji. Zerowa cena jest tu dozwolona: jej potwierdzenie sprawdza formularz przed obliczeniem.</summary>
    public static decimal Net(CalculationProfile profile, decimal qty, decimal price, decimal discountPercent, decimal discountAmount)
        => Calculate(profile, qty, price, discountPercent, discountAmount).Net;

    /// <summary>Kwota netto albo komunikat odmowy (np. rabat kwotowy większy od wartości po rabacie procentowym).</summary>
    public static bool TryNet(CalculationProfile profile, decimal qty, decimal price, decimal discountPercent, decimal discountAmount, out decimal net, out string? error)
    {
        if (discountAmount != decimal.Round(discountAmount, 2))
        {
            (net, error) = (0m, "Rabat kwotowy może mieć najwyżej 2 miejsca po przecinku.");
            return false;
        }
        try
        {
            (net, error) = (Net(profile, qty, price, discountPercent, discountAmount), null);
            return true;
        }
        catch (CalculationException ex)
        {
            (net, error) = (0m, ex.Message);
            return false;
        }
    }
}
