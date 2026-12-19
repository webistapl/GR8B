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

    /// <summary>Rozmiar strony kandydatów czytanych z bazy; wyszukiwanie przegląda wszystkie strony, bez limitu wyników.</summary>
    public const int CandidatePage = 500;

    /// <summary>
    /// Wyrażenie regularne PostgreSQL (dopasowanie bez wielkości liter) z najdłuższego słowa znormalizowanej nazwy, które nie
    /// wyklucza żadnej nazwy o tym samym kluczu: po każdym znaku dopuszcza kropki i znaki łączące (normalizacja usuwa je bez
    /// odstępu, „A.B.C” → „abc”), a każda litera może być też dowolnym znakiem spoza ASCII (diakrytyki: „Łódzka” → „lodzka”).
    /// Dokładne porównanie następuje w pamięci.
    /// </summary>
    internal static string? Probe(string nameKey)
    {
        var word = nameKey.Split(' ', StringSplitOptions.RemoveEmptyEntries).OrderByDescending(w => w.Length).FirstOrDefault();
        if (word == null) return null;
        const string removable = "[.\u0300-\u036f]*";
        var pattern = new StringBuilder();
        foreach (var ch in word)
            pattern.Append(char.IsLetter(ch) ? $"[{ch}\u0080-\uffff]" : ch.ToString()).Append(removable);
        return pattern.ToString();
    }

    /// <summary>Kartoteki spółki z tym samym NIP-em albo nazwą po normalizacji; <paramref name="excludeRecId"/> pomija edytowaną kartotekę.</summary>
    public static async Task<IReadOnlyList<CustomerDuplicate>> FindAsync(AppDbContext db, string dataAreaId, string? name, string? nip,
        long? excludeRecId = null, CancellationToken ct = default)
    {
        var nipKey = NormalizeNip(nip);
        var nameKey = NormalizeName(name);
        if (nipKey == null && nameKey.Length == 0) return [];
        var probe = Probe(nameKey);

        IQueryable<CustTable> Own() => db.CustTables.AsNoTracking().InCompany(dataAreaId)
            .Where(c => excludeRecId == null || c.RecId != excludeRecId);
        var found = new Dictionary<long, CustomerDuplicate>();
        void Check(long recId, string alias, string custName, string? custNip, bool active)
        {
            var sameNip = nipKey != null && NormalizeNip(custNip) == nipKey;
            var sameName = nameKey.Length > 0 && NormalizeName(custName) == nameKey;
            if (!sameNip && !sameName) return;
            var reason = sameNip && sameName ? "ten sam NIP i nazwa" : sameNip ? "ten sam NIP" : "podobna nazwa";
            found[recId] = new CustomerDuplicate(recId, alias, custName, custNip, active, reason);
        }

        // 1. NIP osobno i bez limitu: zawężenie (NIP z samymi znakami alfanumerycznymi kończy się kluczem, także z prefiksem
        //    kraju) jest prawie dokładne, więc dopasowania po NIP nigdy nie giną wśród kandydatów po nazwie.
        if (nipKey != null)
        {
            var byNip = await Own().Where(c => c.Nip != null && Regex.Replace(c.Nip.ToUpper(), "[^0-9A-Z]", "").EndsWith(nipKey))
                .Select(c => new { c.RecId, c.CustAlias, c.CustName, c.Nip, c.IsActive }).ToListAsync(ct);
            foreach (var c in byNip) Check(c.RecId, c.CustAlias, c.CustName, c.Nip, c.IsActive);
        }

        // 2. Nazwa: dołącz wszystkie zapisy spoza ASCII, ponieważ normalizacja Unicode usuwa również znaki łączące poza blokiem U+0300–U+036F.
        // Kandydaci są czytani stronami po RecId aż do końca; dokładne porównanie wykonuje NormalizeName.
        if (probe != null)
        {
            long after = 0;
            while (true)
            {
                var page = await Own().Where(c => c.RecId > after && (Regex.IsMatch(c.CustName, probe, RegexOptions.IgnoreCase)
                    || Regex.IsMatch(c.CustName, @"[^\x00-\x7F]")))
                    .OrderBy(c => c.RecId).Take(CandidatePage)
                    .Select(c => new { c.RecId, c.CustAlias, c.CustName, c.Nip, c.IsActive }).ToListAsync(ct);
                foreach (var c in page) Check(c.RecId, c.CustAlias, c.CustName, c.Nip, c.IsActive);
                if (page.Count < CandidatePage) break;
                after = page[^1].RecId;
            }
        }

        return found.Values.OrderBy(c => c.CustName).ThenBy(c => c.RecId).ToList();
    }
}
