using Gr8B.Engine.Pricing;

namespace Gr8B.Engine;

/// <summary>
/// Kwota pozycji oferty (TSK-019) liczona wspólnym silnikiem (TSK-022) na jawnym profilu testowym.
/// Pozycja oferty nie ma jeszcze kodu podatku ani rabatu kwotowego, więc zwracane jest netto po rabacie procentowym.
/// Profil roboczy nie pozwala wydawać dokumentów (P06, US-032).
/// </summary>
public static class QuotationLineCalculator
{
    public static CalculationProfile Profile => CalculationProfiles.TestPlnHalfUp;

    public static decimal Amount(decimal qty, decimal price, decimal discountPercent)
        => LineCalculator.Calculate(
            new LineInput(qty, price, discountPercent, 0m, TaxRate.Rate("N/A", 0m), ZeroPriceConfirmed: true),
            Profile).Net;
}