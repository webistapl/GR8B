using Gr8B.Companies;
using Gr8B.Models;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Engine
{
    /// <summary>
    /// TSK-016: kartoteka użyta w dokumentach jest wycofywana, nie usuwana. Wycofany rekord znika z nowych wyborów,
    /// ale dokument, który już go wskazuje, pozostaje czytelny i może zachować to samo wskazanie.
    /// </summary>
    public static class MasterDataReferences
    {
        public const string CustomerMissing = "Wybrany klient nie istnieje w tej spółce.";
        public const string CustomerWithdrawn = "Wybrany klient jest wycofany. Wskaż aktywnego klienta.";

        /// <summary>
        /// Zwraca komunikat błędu albo null. Klient musi należeć do spółki i być aktywny, chyba że dokument już go wskazuje
        /// (<paramref name="unchangedCustId"/>): wtedy zapis innych pól nie wymusza zmiany klienta.
        /// </summary>
        public static async Task<string?> CustomerErrorAsync(AppDbContext db, string dataAreaId, long? custId, long? unchangedCustId = null, CancellationToken ct = default)
        {
            if (custId == null) return CustomerMissing;
            var customer = await db.CustTables.AsNoTracking().InCompany(dataAreaId)
                .Where(c => c.RecId == custId).Select(c => new { c.IsActive }).FirstOrDefaultAsync(ct);
            if (customer == null) return CustomerMissing;
            return customer.IsActive || custId == unchangedCustId ? null : CustomerWithdrawn;
        }

        /// <summary>Czy klient jest wskazywany przez jakikolwiek dokument lub kartotekę spółki (wtedy wolno go tylko wycofać).</summary>
        public static async Task<bool> CustomerIsUsedAsync(AppDbContext db, string dataAreaId, long custId, CancellationToken ct = default)
            => await db.SalesQuotationTables.InCompany(dataAreaId).AnyAsync(q => q.CustId == custId, ct)
               || await db.ProjTables.InCompany(dataAreaId).AnyAsync(p => p.CustId == custId, ct)
               || await db.CrmContactPeople.InCompany(dataAreaId).AnyAsync(c => c.CustAccount == custId, ct)
               || await db.SalesOrders.AnyAsync(o => o.CustId == custId, ct)
               || await db.SalesInvoiceTables.InCompany(dataAreaId).AnyAsync(i => i.CustId == custId, ct)
               || await db.CrmActivityTables.AnyAsync(a => a.CustId == custId, ct);
    }
}
