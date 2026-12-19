using Gr8B.Engine;
using Gr8B.Engine.Pricing;

namespace Gr8B.Tests;

/// <summary>US-011: jeden wzór kwot pozycji dokumentów (D15) na jawnie nazwanych, niezatwierdzonych profilach roboczych.</summary>
public class DocumentLineAmountsTests
{
    [Fact]
    public void Control_example_on_the_order_profile_gives_900_207_1107()
    {
        var r = DocumentLineAmounts.Calculate(DocumentLineAmounts.Order("PLN"), 10m, 100m, 10m, 0m, TaxRate.Rate("23", 23m));
        Assert.Equal((900m, 207m, 1107m), (r.Net, r.Tax, r.Gross));
        Assert.Equal(DocumentLineAmounts.OrderProfileVersion, r.ProfileVersion);
        Assert.Equal("PLN", r.Currency);
    }

    [Theory]
    [InlineData("quotation")]
    [InlineData("order")]
    public void Percent_discount_is_applied_before_the_amount_discount_of_the_whole_line(string document)
    {
        var profile = document == "order" ? DocumentLineAmounts.Order() : DocumentLineAmounts.Quotation();
        // 10 × 100 = 1000; −10% = 900; −50 = 850 (nie 1000 − 50 − 10% = 855).
        Assert.Equal(850m, DocumentLineAmounts.Net(profile, 10m, 100m, 10m, 50m));
        Assert.Equal(0m, DocumentLineAmounts.Net(profile, 10m, 100m, 10m, 900m));
    }

    [Fact]
    public void Profiles_keep_the_existing_precision_of_each_document_until_P06_is_approved()
    {
        // Oferta bez zaokrąglenia biznesowego (decyzja #151), zamówienie z dotychczasowymi 2 miejscami.
        Assert.Equal(1.005m, DocumentLineAmounts.Net(DocumentLineAmounts.Quotation(), 3m, 0.335m, 0m, 0m));
        Assert.Equal(1.01m, DocumentLineAmounts.Net(DocumentLineAmounts.Order(), 3m, 0.335m, 0m, 0m));
        Assert.Equal(1.005m, QuotationLineCalculator.Amount(3m, 0.335m, 0m));
        Assert.Equal(1.01m, SalesOrderConfirmationService.LineTotal(3m, 0.335m, 0m));
        Assert.False(DocumentLineAmounts.Quotation().IsApproved);
        Assert.False(DocumentLineAmounts.Order().IsApproved);
        Assert.Throws<CalculationException>(() => DocumentLineAmounts.Order().RequireApprovedForIssuing());
    }

    [Theory]
    [InlineData(901, "większy od wartości po rabacie procentowym")]
    [InlineData(-1, "nie może być ujemny")]
    [InlineData(0.005, "2 miejsca")]
    public void Invalid_amount_discount_is_refused_not_clamped(decimal discountAmount, string message)
    {
        Assert.False(DocumentLineAmounts.TryNet(DocumentLineAmounts.Order(), 10m, 100m, 10m, discountAmount, out _, out var error));
        Assert.Contains(message, error);
    }
}
