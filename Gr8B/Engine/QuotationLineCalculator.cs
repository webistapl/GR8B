namespace Gr8B.Engine;

/// <summary>
/// Jedyne miejsce wyliczenia kwoty pozycji oferty (TSK-019). Zaokrąglenia i profil walut/podatków
/// zostaną uzgodnione w TSK-021/TSK-022; do tego czasu wzór pozostaje taki jak dotychczas, bez zaokrąglania.
/// </summary>
public static class QuotationLineCalculator
{
    public static decimal Amount(decimal qty, decimal price, decimal discountPercent)
        => qty * price * (1 - discountPercent / 100m);
}