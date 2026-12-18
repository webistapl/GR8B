using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Engine;

/// <summary>
/// Bezpieczne ponowienie utworzenia dokumentu (US-007). Formularz niesie token jednej operacji nadany przez serwer.
/// Przed rezerwacją numeru operacja jest zajmowana w transakcji dokumentu instrukcją INSERT ... ON CONFLICT DO NOTHING:
/// równoległe żądanie z tym samym tokenem czeka na zakończenie pierwszego i nie rezerwuje numeru, a po jego
/// zatwierdzeniu odnajduje zapisany wynik. Wycofanie transakcji usuwa zajęcie, więc nie zostaje wynik bez dokumentu.
/// </summary>
public sealed class DocumentCreateOperations
{
    /// <summary>Stały kod rodzaju dokumentu: nagłówek oferty sprzedaży.</summary>
    public const string SalesQuotation = "SalesQuotation";

    private readonly AppDbContext _context;

    public DocumentCreateOperations(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>Zatwierdzona operacja o tej tożsamości albo null.</summary>
    public Task<DocumentCreateOperation?> FindAsync(string dataAreaId, string documentType, string accountId, Guid token, CancellationToken ct = default) =>
        _context.DocumentCreateOperations.AsNoTracking().FirstOrDefaultAsync(o =>
            o.DataAreaId == dataAreaId && o.DocumentType == documentType && o.AccountId == accountId && o.OperationToken == token, ct);

    /// <summary>
    /// Zajmuje operację w bieżącej transakcji kontekstu. Zwraca RecId zajęcia albo null, gdy operacja o tej tożsamości
    /// została już zatwierdzona (także przez równoległe żądanie, na którego zakończenie instrukcja czeka).
    /// </summary>
    public async Task<long?> TryClaimAsync(string dataAreaId, string documentType, string accountId, Guid token, string requestHash, CancellationToken ct = default)
    {
        if (_context.Database.CurrentTransaction == null)
            throw new InvalidOperationException("Zajęcie operacji tworzenia wymaga transakcji dokumentu.");
        var claimed = await _context.Database.SqlQuery<long>($@"
INSERT INTO erp.""DocumentCreateOperation"" (""DataAreaId"", ""DocumentType"", ""AccountId"", ""OperationToken"", ""RequestHash"", ""CreatedDateTime"")
VALUES ({dataAreaId}, {documentType}, {accountId}, {token}, {requestHash}, {DateTime.UtcNow})
ON CONFLICT (""DataAreaId"", ""DocumentType"", ""AccountId"", ""OperationToken"") DO NOTHING
RETURNING ""RecId"" AS ""Value""").ToListAsync(ct);
        return claimed.Count == 1 ? claimed[0] : null;
    }

    /// <summary>Wiąże zajętą operację z utworzonym dokumentem; w tej samej transakcji co zapis dokumentu.</summary>
    public async Task CompleteAsync(long claimRecId, long documentRecId, CancellationToken ct = default)
    {
        var updated = await _context.DocumentCreateOperations
            .Where(o => o.RecId == claimRecId && o.DocumentRecId == null)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.DocumentRecId, documentRecId), ct);
        if (updated != 1)
            throw new InvalidOperationException("Operacja tworzenia nie jest zajęta przez to żądanie.");
    }

    /// <summary>Skrót SHA-256 (hex) znormalizowanych pól żądania; kolejność i format pól są częścią kontraktu.</summary>
    public static string Hash(params object?[] parts)
    {
        var text = new StringBuilder();
        foreach (var part in parts)
        {
            var value = part switch
            {
                null => "\u2400",
                DateTime d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
                _ => part.ToString()
            };
            // Długość przed wartością: granice pól są jednoznaczne niezależnie od treści.
            text.Append(value!.Length).Append(':').Append(value).Append('|');
        }
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString()))).ToLowerInvariant();
    }
}
