using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Gr8B.Companies;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Engine;

/// <summary>Kartoteka podobna do zapisywanej: do wyboru zamiast zakładania cichego duplikatu (proces 5.1).</summary>
public sealed record CustomerDuplicate(long RecId, string CustAlias, string CustName, string? Nip, bool IsActive, string Reason);

/// <summary>
/// TSK-015 / US-008: wykrywanie potencjalnych duplikatów klienta w obrębie jednej spółki. Ten sam NIP (po usunięciu
/// prefiksu kraju, spacji i myślników) albo ta sama nazwa po pominięciu formy prawnej, wielkości liter, znaków
/// diakrytycznych i interpunkcji daje ostrzeżenie. Wynik jest podpowiedzią dla użytkownika, nie regułą unikalności:
/// zapis po jawnym potwierdzeniu jest dozwolony.
/// </summary>
public static partial class CustomerDuplicateFinder
{
    // Formy prawne pomijane przy porównaniu nazw (zapis po normalizacji: małe litery, bez kropek i diakrytyków).
    private static readonly string[] LegalForms =
    [
        "sp z oo sp k", "sp z oo spk", "sp z oo sk", "sp z oo", "spolka z ograniczona odpowiedzialnoscia", "spolka akcyjna", "spolka jawna",
        "spolka komandytowa", "spolka cywilna", "sp k", "spk", "sp j", "spj", "sc", "sa", "sj", "sk", "ska", "gmbh", "ltd", "llc", "inc", "ag"
    ];

    [GeneratedRegex("[^0-9A-Z]")]
    private static partial Regex NonAlphanumeric();

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NameSeparators();

    /// <summary>NIP do porównania: wielkie litery i cyfry, bez prefiksu PL; null, gdy nic nie zostaje.</summary>
    public static string? NormalizeNip(string? nip)
    {
        if (string.IsNullOrWhiteSpace(nip)) return null;
        var value = NonAlphanumeric().Replace(nip.ToUpperInvariant(), "");
        if (value.StartsWith("PL", StringComparison.Ordinal)) value = value[2..];
        return value.Length == 0 ? null : value;
    }

    /// <summary>Nazwa do porównania: bez diakrytyków, interpunkcji, nadmiarowych spacji i końcowej formy prawnej.</summary>
    public static string NormalizeName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "";
        var decomposed = name.Trim().ToLowerInvariant().Replace('ł', 'l').Normalize(NormalizationForm.FormD);
        var plain = new StringBuilder(decomposed.Length);
        foreach (var ch in decomposed)
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                plain.Append(ch);
        // Kropki skrótów są usuwane bez odstępu („S.A.” → „sa”, „o.o.” → „oo”), pozostałe separatory dają odstęp.
        var words = NameSeparators().Replace(plain.ToString().Replace(".", ""), " ").Trim();
        foreach (var form in LegalForms)
            if (words.EndsWith(" " + form, StringComparison.Ordinal))
            {
                words = words[..^(form.Length + 1)].Trim();
                break;
            }
        return words;
    }

    /// <summary>
    /// Wzorzec ILIKE z najdłuższego słowa znormalizowanej nazwy. Litery, które w polszczyźnie mają odpowiednik
    /// diakrytyczny, zastępuje „_”, więc „lodzka” znajduje także zapis „Łódzka”; dokładne porównanie następuje w pamięci.
    /// </summary>
    private static string? Probe(string nameKey)
    {
        var word = nameKey.Split(' ', StringSplitOptions.RemoveEmptyEntries).OrderByDescending(w => w.Length).FirstOrDefault();
        if (word == null) return null;
        return "%" + new string(word.Select(ch => "acelnosz".Contains(ch) ? '_' : ch).ToArray()) + "%";
    }

    /// <summary>Kartoteki spółki z tym samym NIP-em albo nazwą po normalizacji; <paramref name="excludeRecId"/> pomija edytowaną kartotekę.</summary>
    public static async Task<IReadOnlyList<CustomerDuplicate>> FindAsync(AppDbContext db, string dataAreaId, string? name, string? nip,
        long? excludeRecId = null, CancellationToken ct = default)
    {
        var nipKey = NormalizeNip(nip);
        var nameKey = NormalizeName(name);
        var probe = Probe(nameKey);
        if (nipKey == null && nameKey.Length == 0) return [];

        // Zawężenie w bazie: NIP z samymi znakami alfanumerycznymi kończy się kluczem (także z prefiksem kraju) albo nazwa
        // zawiera najdłuższe słowo nazwy; dokładna reguła jest sprawdzana niżej, w pamięci.
        var nameLike = probe;
        var candidates = await db.CustTables.AsNoTracking().InCompany(dataAreaId)
            .Where(c => excludeRecId == null || c.RecId != excludeRecId)
            .Where(c => (nipKey != null && c.Nip != null && Regex.Replace(c.Nip.ToUpper(), "[^0-9A-Z]", "").EndsWith(nipKey))
                        || (nameLike != null && EF.Functions.ILike(c.CustName, nameLike)))
            .Select(c => new { c.RecId, c.CustAlias, c.CustName, c.Nip, c.IsActive })
            .Take(200)
            .ToListAsync(ct);

        var result = new List<CustomerDuplicate>();
        foreach (var c in candidates.OrderBy(c => c.CustName).ThenBy(c => c.RecId))
        {
            var sameNip = nipKey != null && NormalizeNip(c.Nip) == nipKey;
            var sameName = nameKey.Length > 0 && NormalizeName(c.CustName) == nameKey;
            if (!sameNip && !sameName) continue;
            var reason = sameNip && sameName ? "ten sam NIP i nazwa" : sameNip ? "ten sam NIP" : "podobna nazwa";
            result.Add(new CustomerDuplicate(c.RecId, c.CustAlias, c.CustName, c.Nip, c.IsActive, reason));
        }
        return result;
    }
}
