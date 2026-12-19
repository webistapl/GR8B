using Gr8B.Engine.Pricing;

namespace Gr8B.Engine;

/// <summary>Kwota pozycji oferty: wspólna kalkulacja dokumentów (<see cref="DocumentLineAmounts"/>, US-011).</summary>
public static class QuotationLineCalculator
{
    public static decimal Amount(decimal qty, decimal price, decimal discountPercent, decimal discountAmount = 0m)
        => DocumentLineAmounts.Net(DocumentLineAmounts.Quotation(), qty, price, discountPercent, discountAmount);
}
