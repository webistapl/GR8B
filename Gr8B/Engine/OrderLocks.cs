using Gr8B.Models;
using Microsoft.EntityFrameworkCore;

namespace Gr8B.Engine;

/// <summary>
/// Blokada zamówienia na czas transakcji (SELECT ... FOR UPDATE). Zapisy ilości (realizacja, odwrócenie, anulowanie reszty)
/// serializują się na wierszu zamówienia, więc sprawdzenie pozostałej ilości i zapis są atomowe także przy równoległych sesjach.
/// Blokada nie zmienia tokenu wersji (xmin) zamówienia.
/// </summary>
/// <summary>
/// Blokada wiersza szansy (TSK-017, review P1): powiązanie oferty z szansą, zmiana klienta szansy, zamknięcie ręczne i wygrana
/// sprawdzają stan szansy po zajęciu tej samej blokady i zapisują w tej samej transakcji, więc żadna kolejność sesji
/// nie dopnie oferty do zamkniętej szansy ani do szansy innego klienta.
/// </summary>
internal static class OpportunityLocks
{
    public static async Task LockAsync(AppDbContext db, string dataAreaId, long opportunityId, CancellationToken ct)
    {
        var entity = db.Model.FindEntityType(typeof(CrmOpportunityTable))!;
        var table = $"\"{entity.GetSchema()}\".\"{entity.GetTableName()}\"";
        await db.Database.ExecuteSqlRawAsync($"SELECT 1 FROM {table} WHERE \"RecId\" = {{0}} AND \"DataAreaId\" = {{1}} FOR UPDATE",
            new object[] { opportunityId, dataAreaId }, ct);
    }
}

internal static class OrderLocks
{
    public static async Task LockAsync(AppDbContext db, long orderId, CancellationToken ct)
    {
        var entity = db.Model.FindEntityType(typeof(Gr8B.Models.SalesOrder))!;
        var table = $"\"{entity.GetSchema()}\".\"{entity.GetTableName()}\"";
        await db.Database.ExecuteSqlRawAsync($"SELECT 1 FROM {table} WHERE \"RecId\" = {{0}} FOR UPDATE", new object[] { orderId }, ct);
    }
}
