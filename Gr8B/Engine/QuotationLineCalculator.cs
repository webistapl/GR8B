namespace Gr8B.Engine;

/// <summary>
/// Dotychczasowa kwota roboczej pozycji, bez narzucania profilu TEST-PLN dokumentom innych walut.
/// Wspólny silnik Pricing wymaga osobnego podłączenia jawnego, utrwalonego profilu dokumentu (US-032).
/// </summary>
public static class QuotationLineCalculator
{
    public static decimal Amount(decimal qty, decimal price, decimal discountPercent)
        => qty * price * (1m - discountPercent / 100m);
}
