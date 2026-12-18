using System.Globalization;

namespace Gr8B.Engine;

/// <summary>
/// Prezentacja kwoty w walucie dokumentu (kod z oferty, bez stałej PLN i bez kultury serwera). Tylko wyświetlanie:
/// nie ustala profilu walut, zaokrągleń ani przeliczeń (P06).
/// </summary>
public static class MoneyFormat
{
    private static readonly CultureInfo Display = CultureInfo.GetCultureInfo("pl-PL");

    public static string Format(decimal amount, string? currencyCode)
    {
        var number = amount.ToString("N2", Display);
        return string.IsNullOrWhiteSpace(currencyCode) ? number : number + " " + currencyCode.Trim();
    }
}
