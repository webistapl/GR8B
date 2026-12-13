using System.Text.RegularExpressions;

namespace Gr8B.Engine;

/// <summary>Błąd konfiguracji lub użycia numeratora (brak numeratora spółki, niepoprawny format).</summary>
public sealed class NumberSequenceException : Exception
{
    public NumberSequenceException(string message) : base(message) { }
}

/// <summary>
/// Kontrakt formatu numeru: dokładnie jeden znacznik licznika <c>{###}</c>...<c>{#########}</c> (liczba # = szerokość z zerami),
/// opcjonalnie znaczniki okresu {yyyy} {yy} {MM} {dd} {MMdd} {yyyyMMdd}. Numerator z rocznym resetem musi mieć rok w formacie,
/// inaczej po resecie powstałyby duplikaty numerów.
/// </summary>
public static class NumberSequenceFormat
{
    private static readonly Regex Counter = new(@"\{(#{3,9})\}", RegexOptions.Compiled);
    private static readonly string[] PeriodTokens = { "{yyyyMMdd}", "{yyyy}", "{yy}", "{MMdd}", "{MM}", "{dd}" };

    public static void Validate(string? format, bool resetAnnually)
    {
        if (string.IsNullOrWhiteSpace(format))
            throw new NumberSequenceException("Format numeratora jest pusty.");
        var counters = Counter.Matches(format);
        if (counters.Count != 1)
            throw new NumberSequenceException("Format numeratora musi zawierać dokładnie jeden znacznik licznika, np. {####}.");
        if (resetAnnually && !format.Contains("{yyyy}") && !format.Contains("{yy}") && !format.Contains("{yyyyMMdd}"))
            throw new NumberSequenceException("Numerator z rocznym resetem musi zawierać rok ({yyyy}, {yy} lub {yyyyMMdd}).");
    }

    public static string Render(string format, int number, DateTime utcNow)
    {
        var match = Counter.Match(format);
        var text = format.Remove(match.Index, match.Length)
            .Insert(match.Index, number.ToString("D" + match.Groups[1].Length, System.Globalization.CultureInfo.InvariantCulture));
        foreach (var token in PeriodTokens)
            text = text.Replace(token, utcNow.ToString(token.Trim('{', '}'), System.Globalization.CultureInfo.InvariantCulture));
        return text;
    }
}