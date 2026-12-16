using System.Globalization;

namespace Gr8B.Engine.Pricing;

/// <summary>
/// Wersjonowany profil kalkulacji: waluta, precyzja kwot i reguła zaokrąglenia.
/// <see cref="IsApproved"/> = false oznacza profil roboczy/testowy: wolno na nim edytować dokumenty robocze,
/// ale nie wolno wydawać wersji oferty, potwierdzać zamówień, zatwierdzać rozliczeń ani eksportować (P06, US-032).
/// </summary>
public sealed record CalculationProfile(string Version, string Currency, int AmountDecimals, MidpointRounding Rounding, bool IsApproved)
{
    public decimal Round(decimal value) => Math.Round(value, AmountDecimals, Rounding);

    /// <summary>Wydanie dokumentu na profilu niezatwierdzonym jest odrzucane.</summary>
    public void RequireApprovedForIssuing()
    {
        if (!IsApproved)
            throw new CalculationException($"Profil kalkulacji '{Version}' nie jest zatwierdzony (P06); dokumentu nie można wydać ani zatwierdzić.");
    }
}

public static class CalculationProfiles
{
    /// <summary>Wyłącznie fixture testowy: PLN, 2 miejsca, half-up. Nie jest zatwierdzoną regułą biznesową.</summary>
    public static readonly CalculationProfile TestPlnHalfUp =
        new("TEST-PLN-2-HALF-UP-1", "PLN", 2, MidpointRounding.AwayFromZero, IsApproved: false);
}

public enum TaxKind
{
    /// <summary>Zwykła stawka procentowa (może wynosić 0, to nadal stawka).</summary>
    Rate = 0,
    /// <summary>Zwolnienie: nie jest tożsame ze stawką 0%.</summary>
    Exempt = 1,
    /// <summary>Niepodleganie: nie jest tożsame ze stawką 0%.</summary>
    NotSubject = 2
}

/// <summary>Kod podatku ze stawką procentową (np. 23, a w obliczeniu /100) lub kodem zwolnienia/niepodlegania.</summary>
public sealed record TaxRate(string Code, TaxKind Kind, decimal Percent)
{
    public static TaxRate Rate(string code, decimal percent) => new(code, TaxKind.Rate, percent);
    public static TaxRate Exempt(string code) => new(code, TaxKind.Exempt, 0m);
    public static TaxRate NotSubject(string code) => new(code, TaxKind.NotSubject, 0m);
}

public sealed class CalculationException : Exception
{
    public CalculationException(string message) : base(message) { }
}

public sealed record LineInput(decimal Quantity, decimal UnitPriceNet, decimal DiscountPercent, decimal DiscountAmount, TaxRate Tax, bool ZeroPriceConfirmed = false);

/// <summary>Wynik pozycji z migawką profilu i podatku; zatwierdzone wartości nie są później przeliczane.</summary>
public sealed record LineResult(
    string ProfileVersion, string Currency, decimal Quantity,
    decimal Base, decimal AfterPercentDiscount, decimal DiscountAmount,
    decimal Net, decimal Tax, decimal Gross,
    string TaxCode, TaxKind TaxKind, decimal TaxPercent);

/// <summary>Część rozliczenia (np. 4 z 10 szt.) wraz z udziałem w kwotach pozycji.</summary>
public sealed record PartAmounts(decimal Quantity, decimal DiscountAmount, decimal Net, decimal Tax, decimal Gross)
{
    public static readonly PartAmounts Zero = new(0m, 0m, 0m, 0m, 0m);

    public PartAmounts Add(PartAmounts other) => new(Quantity + other.Quantity, DiscountAmount + other.DiscountAmount, Net + other.Net, Tax + other.Tax, Gross + other.Gross);
}

public sealed record TaxSummaryLine(string TaxCode, TaxKind TaxKind, decimal TaxPercent, decimal Net, decimal Tax, decimal Gross);

public sealed record DocumentTotals(string ProfileVersion, string Currency, decimal Net, decimal Tax, decimal Gross, IReadOnlyList<TaxSummaryLine> ByTax);

/// <summary>Jawny kurs z datą i źródłem; przeliczenie na walutę raportową nigdy nie jest domyślne.</summary>
public sealed record ExchangeRate(string FromCurrency, string ToCurrency, decimal Rate, DateOnly Date, string Source);

/// <summary>
/// Jedyna kalkulacja pozycji, rozliczeń częściowych i podsumowań (TSK-022). Kolejność (D15):
/// Baza = Ilość × Cena; PoRabacieProc = Baza × (1 − Rabat%/100); Netto = PoRabacieProc − RabatKwotowy;
/// VAT = Netto × Stawka/100; Brutto = Netto + VAT. Zaokrąglenia wg profilu: Netto i VAT zaokrąglane raz,
/// z wartości niezaokrąglonych; Brutto = Netto + VAT.
/// </summary>
public static class LineCalculator
{
    private const int MaxScale = 6;

    public static LineResult Calculate(LineInput input, CalculationProfile profile)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(profile);
        Validate(input);

        var baseValue = input.Quantity * input.UnitPriceNet;
        var afterPercent = baseValue * (1m - input.DiscountPercent / 100m);
        if (input.DiscountAmount > afterPercent)
            throw new CalculationException("Rabat kwotowy nie może być większy od wartości po rabacie procentowym.");

        var net = profile.Round(afterPercent - input.DiscountAmount);
        var percent = input.Tax.Kind == TaxKind.Rate ? input.Tax.Percent : 0m;
        var tax = profile.Round(net * percent / 100m);
        return new LineResult(
            profile.Version, profile.Currency, input.Quantity,
            profile.Round(baseValue), profile.Round(afterPercent), input.DiscountAmount,
            net, tax, net + tax,
            input.Tax.Code, input.Tax.Kind, percent);
    }

    /// <summary>
    /// Udział części w pozycji: proporcjonalnie do ilości, a część domykająca ilość pozycji przejmuje resztę
    /// zaokrągleń, więc suma części zawsze równa się całości. Część nie przekracza pozostałej kwoty.
    /// </summary>
    public static PartAmounts SettlePart(LineResult whole, PartAmounts alreadySettled, decimal partQuantity, CalculationProfile profile)
    {
        ArgumentNullException.ThrowIfNull(whole);
        ArgumentNullException.ThrowIfNull(alreadySettled);
        ArgumentNullException.ThrowIfNull(profile);
        if (whole.ProfileVersion != profile.Version)
            throw new CalculationException("Profil rozliczenia różni się od profilu pozycji; wartości nie są przeliczane.");
        // Ta sama wersja profilu z inną walutą nie może przejść: kwoty migawki pozycji są w walucie pozycji.
        if (!string.Equals(whole.Currency, profile.Currency, StringComparison.Ordinal))
            throw new CalculationException("Waluta rozliczenia różni się od waluty pozycji; wartości nie są przeliczane.");
        if (partQuantity <= 0)
            throw new CalculationException("Ilość części musi być większa od 0.");
        if (HasTooManyDecimals(partQuantity))
            throw new CalculationException("Ilość ma za dużo miejsc po przecinku.");
        if (alreadySettled.Quantity + partQuantity > whole.Quantity)
            throw new CalculationException("Rozliczenie przekracza ilość pozycji.");

        var isLast = alreadySettled.Quantity + partQuantity == whole.Quantity;
        decimal Share(decimal total, decimal settled)
        {
            var remaining = total - settled;
            if (isLast) return remaining;
            return Math.Min(profile.Round(total * partQuantity / whole.Quantity), remaining);
        }
        var discount = Share(whole.DiscountAmount, alreadySettled.DiscountAmount);
        var net = Share(whole.Net, alreadySettled.Net);
        var tax = Share(whole.Tax, alreadySettled.Tax);
        return new PartAmounts(partQuantity, discount, net, tax, net + tax);
    }

    /// <summary>Podsumowanie dokumentu: sumy pozycji (bez ponownego liczenia) i VAT wg kodu; jedna waluta i jeden profil.</summary>
    public static DocumentTotals Summarize(IReadOnlyCollection<LineResult> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        if (lines.Count == 0)
            throw new CalculationException("Dokument nie ma pozycji.");
        var first = lines.First();
        if (lines.Any(l => l.ProfileVersion != first.ProfileVersion))
            throw new CalculationException("Pozycje mają różne profile kalkulacji.");
        if (lines.Any(l => l.Currency != first.Currency))
            throw new CalculationException("Nie sumujemy pozycji w różnych walutach bez przeliczenia.");

        var byTax = lines
            .GroupBy(l => (l.TaxCode, l.TaxKind, l.TaxPercent))
            .OrderBy(g => g.Key.TaxCode, StringComparer.Ordinal)
            .Select(g => new TaxSummaryLine(g.Key.TaxCode, g.Key.TaxKind, g.Key.TaxPercent, g.Sum(l => l.Net), g.Sum(l => l.Tax), g.Sum(l => l.Gross)))
            .ToList();
        return new DocumentTotals(first.ProfileVersion, first.Currency, byTax.Sum(t => t.Net), byTax.Sum(t => t.Tax), byTax.Sum(t => t.Gross), byTax);
    }

    /// <summary>Przeliczenie kwoty dokumentu na walutę raportową tylko z jawnym kursem; wynik jest zaokrąglany profilem raportowym.</summary>
    public static decimal ConvertToReporting(decimal amount, string documentCurrency, ExchangeRate rate, CalculationProfile reportingProfile)
    {
        ArgumentNullException.ThrowIfNull(rate);
        ArgumentNullException.ThrowIfNull(reportingProfile);
        if (rate.FromCurrency != documentCurrency || rate.ToCurrency != reportingProfile.Currency)
            throw new CalculationException("Kurs nie odpowiada parze walut dokumentu i raportowej.");
        if (rate.Rate <= 0)
            throw new CalculationException("Kurs musi być dodatni.");
        if (string.IsNullOrWhiteSpace(rate.Source))
            throw new CalculationException("Kurs wymaga jawnego źródła.");
        return reportingProfile.Round(amount * rate.Rate);
    }

    private static void Validate(LineInput input)
    {
        if (input.Quantity <= 0) throw new CalculationException("Ilość musi być większa od 0.");
        if (input.UnitPriceNet < 0) throw new CalculationException("Cena nie może być ujemna.");
        if (input.UnitPriceNet == 0 && !input.ZeroPriceConfirmed)
            throw new CalculationException("Zerowa cena wymaga jawnego potwierdzenia.");
        if (input.DiscountPercent < 0 || input.DiscountPercent > 100) throw new CalculationException("Rabat musi mieścić się w przedziale 0-100%.");
        if (input.DiscountAmount < 0) throw new CalculationException("Rabat kwotowy nie może być ujemny.");
        if (HasTooManyDecimals(input.Quantity) || HasTooManyDecimals(input.UnitPriceNet))
            throw new CalculationException($"Ilość i cena mają najwyżej {MaxScale} miejsc po przecinku.");
        if (string.IsNullOrWhiteSpace(input.Tax?.Code)) throw new CalculationException("Pozycja wymaga kodu podatku.");
        if (input.Tax.Kind == TaxKind.Rate && (input.Tax.Percent < 0 || input.Tax.Percent > 100))
            throw new CalculationException("Stawka podatku musi mieścić się w przedziale 0-100%.");
        if (input.Tax.Kind != TaxKind.Rate && input.Tax.Percent != 0)
            throw new CalculationException("Zwolnienie i niepodleganie nie mają stawki procentowej.");
    }

    private static bool HasTooManyDecimals(decimal value)
        => value != Math.Round(value, MaxScale);
}