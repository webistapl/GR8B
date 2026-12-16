using Gr8B.Engine.Pricing;

namespace Gr8B.Tests;

/// <summary>TSK-022: wspólna kalkulacja na jawnym profilu testowym (PLN, 2 miejsca, half-up); profil nie jest zatwierdzoną regułą (P06).</summary>
public class LineCalculatorTests
{
    private static readonly CalculationProfile P = CalculationProfiles.TestPlnHalfUp;
    private static readonly TaxRate Vat23 = TaxRate.Rate("23", 23m);

    private static LineInput Line(decimal qty = 10m, decimal price = 100m, decimal pct = 10m, decimal amount = 0m, TaxRate? tax = null, bool zero = false)
        => new(qty, price, pct, amount, tax ?? Vat23, zero);

    [Fact]
    public void Control_example_gives_net_vat_and_gross_of_the_specification()
    {
        var r = LineCalculator.Calculate(Line(), P);
        Assert.Equal((1000m, 900m, 900m, 207m, 1107m), (r.Base, r.AfterPercentDiscount, r.Net, r.Tax, r.Gross));
        Assert.Equal(P.Version, r.ProfileVersion);
        Assert.Equal("PLN", r.Currency);
    }

    [Fact]
    public void Parts_4_and_6_sum_to_the_whole_without_amount_discount()
    {
        var whole = LineCalculator.Calculate(Line(), P);
        var a = LineCalculator.SettlePart(whole, PartAmounts.Zero, 4m, P);
        var b = LineCalculator.SettlePart(whole, a, 6m, P);
        Assert.Equal((360m, 82.80m, 442.80m), (a.Net, a.Tax, a.Gross));
        Assert.Equal((540m, 124.20m, 664.20m), (b.Net, b.Tax, b.Gross));
        var sum = a.Add(b);
        Assert.Equal((whole.Net, whole.Tax, whole.Gross, whole.Quantity), (sum.Net, sum.Tax, sum.Gross, sum.Quantity));
    }

    [Fact]
    public void Amount_discount_is_applied_after_percent_and_split_proportionally()
    {
        var whole = LineCalculator.Calculate(Line(amount: 50m), P);
        Assert.Equal((850m, 195.50m, 1045.50m), (whole.Net, whole.Tax, whole.Gross));
        var a = LineCalculator.SettlePart(whole, PartAmounts.Zero, 4m, P);
        var b = LineCalculator.SettlePart(whole, a, 6m, P);
        Assert.Equal((20m, 340m, 78.20m), (a.DiscountAmount, a.Net, a.Tax));
        Assert.Equal((30m, 510m, 117.30m), (b.DiscountAmount, b.Net, b.Tax));
        Assert.Equal(whole.DiscountAmount, a.Add(b).DiscountAmount);
    }

    [Fact]
    public void Last_part_takes_the_rounding_remainder_so_parts_always_sum_to_the_whole()
    {
        // 3 szt. po 33,33 = 99,99; VAT 23% = 22,9977 -> 23,00; części po 1 szt.
        var whole = LineCalculator.Calculate(Line(qty: 3m, price: 33.33m, pct: 0m), P);
        var settled = PartAmounts.Zero;
        for (var i = 0; i < 3; i++)
            settled = settled.Add(LineCalculator.SettlePart(whole, settled, 1m, P));
        Assert.Equal((whole.Net, whole.Tax, whole.Gross), (settled.Net, settled.Tax, settled.Gross));
    }

    [Fact]
    public void Parts_never_exceed_the_remaining_amount_even_when_every_share_rounds_up()
    {
        // Netto 0,05 na 10 szt.: każda część po zaokrągleniu dałaby 0,01 (0,09 > 0,05).
        var whole = LineCalculator.Calculate(Line(qty: 10m, price: 0.005m, pct: 0m, tax: TaxRate.Rate("0", 0m)), P);
        Assert.Equal(0.05m, whole.Net);
        var settled = PartAmounts.Zero;
        for (var i = 0; i < 10; i++)
        {
            var part = LineCalculator.SettlePart(whole, settled, 1m, P);
            Assert.True(part.Net >= 0m);
            settled = settled.Add(part);
        }
        Assert.Equal(whole.Net, settled.Net);
    }

    [Fact]
    public void Partial_settlement_leaves_remaining_quantity_and_rejects_overrun()
    {
        var whole = LineCalculator.Calculate(Line(), P);
        var a = LineCalculator.SettlePart(whole, PartAmounts.Zero, 4m, P);
        Assert.Throws<CalculationException>(() => LineCalculator.SettlePart(whole, a, 7m, P));
        Assert.Throws<CalculationException>(() => LineCalculator.SettlePart(whole, a, 0m, P));
        var b = LineCalculator.SettlePart(whole, a, 5m, P); // 5 z pozostałych 6, resztę można rozliczyć później
        Assert.Equal(450m, b.Net);
        Assert.Equal(90m, whole.Net - a.Net - b.Net);
    }

    [Theory]
    [InlineData("3", "0.335", "0", "1.01")]   // 1,005 half-up
    [InlineData("1", "0.125", "0", "0.13")]
    [InlineData("1", "0.124", "0", "0.12")]
    public void Net_is_rounded_half_up_to_two_places(string qty, string price, string pct, string expected)
        => Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture),
            LineCalculator.Calculate(Line(qty: decimal.Parse(qty, System.Globalization.CultureInfo.InvariantCulture), price: decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture), pct: decimal.Parse(pct, System.Globalization.CultureInfo.InvariantCulture)), P).Net);

    [Fact]
    public void Tax_is_rounded_half_up_from_the_rounded_net()
    {
        var r = LineCalculator.Calculate(Line(qty: 1m, price: 0.50m, pct: 0m), P); // 0,50 * 23% = 0,115
        Assert.Equal((0.50m, 0.12m, 0.62m), (r.Net, r.Tax, r.Gross));
    }

    [Fact]
    public void Exempt_and_not_subject_codes_are_not_a_zero_percent_rate()
    {
        var zero = LineCalculator.Calculate(Line(tax: TaxRate.Rate("0", 0m)), P);
        var exempt = LineCalculator.Calculate(Line(tax: TaxRate.Exempt("ZW")), P);
        var notSubject = LineCalculator.Calculate(Line(tax: TaxRate.NotSubject("NP")), P);
        Assert.All(new[] { zero, exempt, notSubject }, r => Assert.Equal(0m, r.Tax));
        Assert.Equal(TaxKind.Rate, zero.TaxKind);
        Assert.Equal(TaxKind.Exempt, exempt.TaxKind);
        Assert.Equal(TaxKind.NotSubject, notSubject.TaxKind);
        var totals = LineCalculator.Summarize(new[] { zero, exempt, notSubject, LineCalculator.Calculate(Line(), P) });
        Assert.Equal(new[] { "0", "23", "NP", "ZW" }, totals.ByTax.Select(t => t.TaxCode).ToArray());
        Assert.Equal(3600m, totals.Net);
        Assert.Equal(207m, totals.Tax);
        Assert.Equal(3807m, totals.Gross);
    }

    [Fact]
    public void Invalid_input_is_rejected()
    {
        Assert.Throws<CalculationException>(() => LineCalculator.Calculate(Line(qty: 0m), P));
        Assert.Throws<CalculationException>(() => LineCalculator.Calculate(Line(price: -1m), P));
        Assert.Throws<CalculationException>(() => LineCalculator.Calculate(Line(pct: 100.01m), P));
        Assert.Throws<CalculationException>(() => LineCalculator.Calculate(Line(pct: -1m), P));
        Assert.Throws<CalculationException>(() => LineCalculator.Calculate(Line(amount: -1m), P));
        Assert.Throws<CalculationException>(() => LineCalculator.Calculate(Line(amount: 900.01m), P));       // > wartość po rabacie procentowym
        Assert.Throws<CalculationException>(() => LineCalculator.Calculate(Line(qty: 1.0000001m), P));      // > 6 miejsc
        Assert.Throws<CalculationException>(() => LineCalculator.Calculate(Line(tax: TaxRate.Rate("", 23m)), P));
        Assert.Throws<CalculationException>(() => LineCalculator.Calculate(Line(tax: TaxRate.Rate("X", 101m)), P));
        Assert.Throws<CalculationException>(() => LineCalculator.Calculate(Line(tax: new TaxRate("ZW", TaxKind.Exempt, 5m)), P));
        Assert.Equal(900m, LineCalculator.Calculate(Line(amount: 900m), P).DiscountAmount);                 // równy: dozwolone
    }

    [Fact]
    public void Zero_price_requires_an_explicit_confirmation()
    {
        Assert.Throws<CalculationException>(() => LineCalculator.Calculate(Line(price: 0m), P));
        var r = LineCalculator.Calculate(Line(price: 0m, zero: true), P);
        Assert.Equal(0m, r.Net);
    }

    [Fact]
    public void Document_and_reporting_currency_are_kept_apart()
    {
        var eurProfile = P with { Version = "TEST-EUR", Currency = "EUR" };
        var pln = LineCalculator.Calculate(Line(), P);
        var eur = LineCalculator.Calculate(Line(), eurProfile);
        Assert.Throws<CalculationException>(() => LineCalculator.Summarize(new[] { pln, eur })); // brak sumowania PLN i EUR
        var rate = new ExchangeRate("EUR", "PLN", 4.3215m, new DateOnly(2026, 12, 1), "test");
        Assert.Equal(3889.35m, LineCalculator.ConvertToReporting(eur.Net, "EUR", rate, P));
        Assert.Throws<CalculationException>(() => LineCalculator.ConvertToReporting(eur.Net, "PLN", rate, P));
        Assert.Throws<CalculationException>(() => LineCalculator.ConvertToReporting(eur.Net, "EUR", rate with { Source = " " }, P));
        Assert.Throws<CalculationException>(() => LineCalculator.ConvertToReporting(eur.Net, "EUR", rate with { Rate = 0m }, P));
    }

    [Fact]
    public void Settlement_with_another_profile_is_refused_and_approved_snapshot_is_not_recalculated()
    {
        var whole = LineCalculator.Calculate(Line(), P);
        var other = P with { Version = "TEST-OTHER" };
        Assert.Throws<CalculationException>(() => LineCalculator.SettlePart(whole, PartAmounts.Zero, 4m, other));

        // Ta sama wersja profilu, ale inna waluta: odrzucone bez przeliczenia, również dla kolejnej części.
        var sameVersionOtherCurrency = P with { Currency = "EUR" };
        var ex = Assert.Throws<CalculationException>(() => LineCalculator.SettlePart(whole, PartAmounts.Zero, 4m, sameVersionOtherCurrency));
        Assert.Contains("Waluta", ex.Message);
        var first = LineCalculator.SettlePart(whole, PartAmounts.Zero, 4m, P);
        Assert.Throws<CalculationException>(() => LineCalculator.SettlePart(whole, first, 6m, sameVersionOtherCurrency));
        Assert.Equal(whole.Net - first.Net, LineCalculator.SettlePart(whole, first, 6m, P).Net); // zgodny profil nadal działa
        // Zmiana ceny po zatwierdzeniu nie zmienia zapisanego wyniku: wynik jest wartością, nie referencją do danych wejściowych.
        var again = LineCalculator.Calculate(Line(price: 120m), P);
        Assert.NotEqual(whole.Net, again.Net);
        Assert.Equal(900m, whole.Net);
    }

    [Fact]
    public void Test_profile_is_not_approved_and_cannot_issue_documents()
    {
        Assert.False(P.IsApproved);
        Assert.Throws<CalculationException>(() => P.RequireApprovedForIssuing());

    }

    [Fact]
    public void Draft_quotation_adapter_does_not_apply_the_test_profile_to_persisted_amounts()
    {
        Assert.Equal(1.005m, Gr8B.Engine.QuotationLineCalculator.Amount(3m, 0.335m, 0m));
        Assert.Equal(1.01m, LineCalculator.Calculate(Line(qty: 3m, price: 0.335m, pct: 0m), P).Net);
    }
}